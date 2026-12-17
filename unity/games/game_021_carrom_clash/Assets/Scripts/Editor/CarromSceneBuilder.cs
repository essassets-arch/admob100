using System.IO;
using Emperor.Core;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Emperor.CarromClash.Editor
{
    /// <summary>
    /// One-Click & Batchmode Scene + Static TMP SDF Font + URP Tactile Material + UI Sprite Builder
    /// for Carrom Clash (Unity 6.3 LTS).
    /// </summary>
    public static class CarromSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/CarromClashStudio.unity";
        private const string RoundedSpritePath = "Assets/Resources/Art/UI/RoundedCard.png";
        private const string CircleSpritePath = "Assets/Resources/Art/UI/CircleDot.png";
        private const string StudioCardMatPath = "Assets/Resources/Materials/EmperorStudioCardBase.mat";
        private const string BuildConfigPath = "Assets/Resources/CarromBuildConfig.asset";

        [MenuItem("Emperor/Carrom Clash/Build Full Tactile Studio Scene")]
        public static void BuildFullScene()
        {
            EnsureTmpSettingsAsset();
            BakeStudioTmpFonts();
            GenerateUiSprites();
            EnsureStudioCardMaterial();
            EnsureTabletop3DMaterials();
            ReimportStudioArtSprites();
            ReimportStudioAudioClips();
            var buildConfig = EnsureBuildConfigAsset();
            ConfigureStudioPlayerSettings();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera (Dark Espresso Walnut #120A06, 22-deg Narrow-FOV Overhead 3D Tabletop Camera) + AudioListener
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.071f, 0.039f, 0.024f, 1f);
            cam.orthographic = false;
            cam.fieldOfView = 22f;
            camGo.tag = "MainCamera";

            // 2. EventSystem (StandaloneInputModule for rock-solid WebGL iPhone Safari + Desktop + Android Touch)
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            esGo.GetComponent<EventSystem>().sendNavigationEvents = false;

            // 3. Systems GameObject (strictly 1 MonoBehaviour per script file)
            var sysGo = new GameObject("CarromSystems",
                typeof(CarromSoundStudio),
                typeof(CarromTabletop3D),
                typeof(CarromAwsClient),
                typeof(CarromDuelSocket),
                typeof(CarromShareCardRenderer),
                typeof(EssPlatformCoreClient),
                typeof(AdMobManager));

            var aws = sysGo.GetComponent<CarromAwsClient>();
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

            // 4. Portrait 1080x1920 Apple Arcade Studio Canvas
            var canvasGo = new GameObject("CarromClashCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CarromClashApp));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.65f;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[CarromClash] Built Unity 6.3 Scene cleanly at {ScenePath} with SDF fonts, URP StudioGradientCard material, and 3D PBR art sprites.");
        }

        private static void EnsureStudioCardMaterial()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StudioCardMatPath)!);
            Shader shader = Shader.Find("Emperor/UI/StudioGradientCard");
            if (shader == null)
            {
                AssetDatabase.ImportAsset("Assets/Shaders/UI/EmperorUI_StudioCard.shader", ImportAssetOptions.ForceSynchronousImport);
                shader = Shader.Find("Emperor/UI/StudioGradientCard");
            }
            if (shader == null)
            {
                Debug.LogWarning("[CarromClash] Emperor/UI/StudioGradientCard shader not found.");
                return;
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(StudioCardMatPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, StudioCardMatPath);
            }
            else
            {
                mat.shader = shader;
            }
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
        }

        public static void EnsureTabletop3DMaterials()
        {
            string[] shaderPaths =
            {
                "Assets/Shaders/UI/EmperorUI_StudioCard.shader",
                "Assets/Resources/Shaders/EmperorCarromUltraWood.shader",
                "Assets/Resources/Shaders/EmperorCarromTurnedPiece.shader",
                "Assets/Resources/Shaders/EmperorCarromBevelSideLit.shader",
                "Assets/Resources/Shaders/EmperorCarromUnlitTex.shader"
            };
            foreach (string sp in shaderPaths)
            {
                if (File.Exists(sp))
                {
                    AssetDatabase.ImportAsset(sp, ImportAssetOptions.ForceSynchronousImport);
                }
            }

            Shader shLit = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Shaders/EmperorCarromBevelSideLit.shader")
                ?? Shader.Find("Emperor/CarromBevelSideLit")
                ?? Shader.Find("Sprites/Default");
            Shader shUnlitTex = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Shaders/EmperorCarromUnlitTex.shader")
                ?? Shader.Find("Emperor/CarromUnlitTex")
                ?? Shader.Find("Sprites/Default");
            Shader shUnlitAlpha = Shader.Find("Sprites/Default");
            Shader shUltraWood = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Shaders/EmperorCarromUltraWood.shader")
                ?? Shader.Find("Emperor/CarromUltraWood")
                ?? shUnlitTex;
            Shader shTurnedPiece = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Shaders/EmperorCarromTurnedPiece.shader")
                ?? Shader.Find("Emperor/CarromTurnedPiece")
                ?? shUnlitAlpha;
            Shader shUiCard = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/UI/EmperorUI_StudioCard.shader")
                ?? Shader.Find("Emperor/UI/StudioGradientCard");

            Directory.CreateDirectory("Assets/Resources/Materials");
            CreateOrUpdateMaterial("Assets/Resources/Materials/CarromTableLit.mat", shLit);
            CreateOrUpdateMaterial("Assets/Resources/Materials/CarromTableUnlitTex.mat", shUnlitTex);
            CreateOrUpdateMaterial("Assets/Resources/Materials/CarromTableUnlitAlpha.mat", shUnlitAlpha);
            CreateOrUpdateMaterial("Assets/Resources/Materials/CarromUltraWood.mat", shUltraWood);
            CreateOrUpdateMaterial("Assets/Resources/Materials/CarromTurnedPiece.mat", shTurnedPiece);

            EnsureAlwaysIncludedShaders(new[] { shUiCard, shLit, shUnlitTex, shUnlitAlpha, shUltraWood, shTurnedPiece });
            AssetDatabase.SaveAssets();
        }

        private static void EnsureAlwaysIncludedShaders(Shader[] shaders)
        {
            UnityEngine.Object gfxAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0];
            var so = new SerializedObject(gfxAsset);
            SerializedProperty arr = so.FindProperty("m_AlwaysIncludedShaders");
            if (arr == null) return;

            bool changed = false;
            foreach (Shader sh in shaders)
            {
                if (sh == null) continue;
                bool exists = false;
                for (int i = 0; i < arr.arraySize; i++)
                {
                    if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh)
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                {
                    int idx = arr.arraySize;
                    arr.InsertArrayElementAtIndex(idx);
                    arr.GetArrayElementAtIndex(idx).objectReferenceValue = sh;
                    changed = true;
                }
            }
            if (changed)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
        }

        private static void CreateOrUpdateMaterial(string matPath, Shader shader)
        {
            if (shader == null) return;
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = shader;
            }
            EditorUtility.SetDirty(mat);
        }

        private static void ReimportStudioAudioClips()
        {
            const string audioFolder = "Assets/Resources/Audio";
            if (!Directory.Exists(audioFolder)) return;
            foreach (string file in Directory.GetFiles(audioFolder, "*.wav", SearchOption.TopDirectoryOnly))
            {
                string assetPath = file.Replace('\\', '/');
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                if (AssetImporter.GetAtPath(assetPath) is AudioImporter ai)
                {
                    ai.forceToMono = true;
                    ai.loadInBackground = false;
                    var sample = ai.defaultSampleSettings;
                    sample.loadType = assetPath.Contains("amb_") ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                    sample.compressionFormat = AudioCompressionFormat.Vorbis;
                    sample.quality = 0.72f;
                    ai.defaultSampleSettings = sample;
                    ai.SaveAndReimport();
                }
            }
        }

        private static void ReimportStudioArtSprites()
        {
            string[] folders =
            {
                "Assets/Resources/Art/Boards3D",
                "Assets/Resources/Art/Pieces3D",
                "Assets/Resources/Art/Icons3D",
                "Assets/Resources/Art/Characters",
                "Assets/Resources/Art/Lounge3D"
            };

            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder)) continue;
                foreach (string file in Directory.GetFiles(folder, "*.png", SearchOption.TopDirectoryOnly))
                {
                    string assetPath = file.Replace('\\', '/');
                    AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                    if (AssetImporter.GetAtPath(assetPath) is TextureImporter ti)
                    {
                        ti.textureType = TextureImporterType.Sprite;
                        ti.spriteImportMode = SpriteImportMode.Single;
                        ti.spritePixelsPerUnit = 100f;
                        ti.alphaIsTransparency = true;
                        ti.mipmapEnabled = false;
                        ti.filterMode = FilterMode.Bilinear;
                        ti.wrapMode = TextureWrapMode.Clamp;
                        ti.textureCompression = TextureImporterCompression.CompressedHQ;
                        ti.maxTextureSize = (folder.EndsWith("Boards3D") || folder.EndsWith("Lounge3D")) ? 1024 : 512;
                        var settings = new TextureImporterSettings();
                        ti.ReadTextureSettings(settings);
                        settings.spriteMeshType = SpriteMeshType.FullRect;
                        ti.SetTextureSettings(settings);
                        ti.SaveAndReimport();
                    }
                }
            }
        }

        private static CarromBuildConfig EnsureBuildConfigAsset()
        {
            Directory.CreateDirectory("Assets/Resources");
            var cfg = AssetDatabase.LoadAssetAtPath<CarromBuildConfig>(BuildConfigPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<CarromBuildConfig>();
                cfg.activeEnvironment = CarromEnvironment.Dev;
                cfg.devApiUrl = "http://127.0.0.1:4201";
                cfg.stagingApiUrl = "https://api-staging.carromclash.app";
                cfg.prodApiUrl = "https://api.carromclash.app";
                cfg.deepLinkBaseUrl = "https://play.carromclash.app";
                cfg.allowSameOriginPort4176InWebGl = true;
                AssetDatabase.CreateAsset(cfg, BuildConfigPath);
                EditorUtility.SetDirty(cfg);
                AssetDatabase.SaveAssets();
            }
            return cfg;
        }

        private static void ConfigureStudioPlayerSettings()
        {
            PlayerSettings.companyName = "Emperor Smart Solutions";
            PlayerSettings.productName = "Carrom Clash";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.emperorsmartsolutions.carromclash");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.emperorsmartsolutions.carromclash");
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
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

        private static void BakeStudioTmpFonts()
        {
            CarromLocalizationFontBaker.BakeAllLanguageFonts();
            return;
        }

        private static void BakeLegacySingleTmpFontsUnused()
        {
            Directory.CreateDirectory("Assets/Resources/Fonts");
            BakeSingleTmpFont("Assets/Fonts/Outfit-Black.ttf", "Assets/Resources/Fonts/Outfit-Black SDF.asset");
            var bodyFont = BakeSingleTmpFont("Assets/Fonts/PlusJakartaSans-Bold.ttf", "Assets/Resources/Fonts/PlusJakartaSans-Bold SDF.asset");
            BakeSingleTmpFont("Assets/Fonts/JetBrainsMono-Bold.ttf", "Assets/Resources/Fonts/JetBrainsMono-Bold SDF.asset");

            var settings = Resources.Load<TMP_Settings>("TMP Settings");
            if (settings != null && bodyFont != null)
            {
                var so = new SerializedObject(settings);
                var prop = so.FindProperty("m_defaultFontAsset");
                if (prop != null)
                {
                    prop.objectReferenceValue = bodyFont;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(settings);
                    AssetDatabase.SaveAssets();
                }
            }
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
                Debug.LogWarning($"[CarromClash] Font TTF not found at {ttfPath}");
                return TMP_Settings.defaultFontAsset;
            }

            if (existing != null) AssetDatabase.DeleteAsset(outAssetPath);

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

        private static void GenerateUiSprites()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(RoundedSpritePath)!);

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
            Object.DestroyImmediate(tex);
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

            // Smooth radial soft shadow / aim dot disc
            var cTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float r = half - 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float dy = (y + 0.5f) - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(r - d + 0.5f);
                    cTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            cTex.Apply();
            File.WriteAllBytes(CircleSpritePath, cTex.EncodeToPNG());
            Object.DestroyImmediate(cTex);
            AssetDatabase.ImportAsset(CircleSpritePath, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(CircleSpritePath) is TextureImporter cti)
            {
                cti.textureType = TextureImporterType.Sprite;
                cti.spriteImportMode = SpriteImportMode.Single;
                cti.spritePixelsPerUnit = 100f;
                cti.mipmapEnabled = false;
                cti.alphaIsTransparency = true;
                cti.SaveAndReimport();
            }
        }
    }
}
