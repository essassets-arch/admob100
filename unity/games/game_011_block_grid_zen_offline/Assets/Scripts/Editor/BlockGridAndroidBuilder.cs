using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Emperor.BlockGridZen.Editor
{
    /// <summary>
    /// Google Play Production Android AAB & Win64 Visual QA Builder for Block Grid Zen (#011).
    /// - Enforces Unity 6 GameActivity manifest invariants + zero test-ad-ID guard + zero URP-locked shaders.
    /// - Enforces API 25+ minSdk, Auto targetSdk (API 35/36), IL2CPP ARM64+ARMv7, Adaptive+Round+Legacy icons.
    /// - Injects permanent Upload Keystore strictly from environment variables (zero secrets in Git!).
    /// </summary>
    public static class BlockGridAndroidBuilder
    {
        public static void ValidateAndroidManifestOrThrow()
        {
            string manifestPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Plugins", "Android", "AndroidManifest.xml"));
            if (!File.Exists(manifestPath))
            {
                throw new Exception($"Missing AndroidManifest.xml at {manifestPath}");
            }
            string xml = File.ReadAllText(manifestPath);
            string[] requiredTokens =
            {
                "com.unity3d.player.UnityPlayerGameActivity",
                "android:theme=\"@style/BaseUnityGameActivityTheme\"",
                "android:name=\"android.app.lib_name\"",
                "android:value=\"game\"",
                "android:name=\"unityplayer.UnityActivity\"",
                "android:hardwareAccelerated=\"true\""
            };
            foreach (string token in requiredTokens)
            {
                if (!xml.Contains(token, StringComparison.Ordinal))
                {
                    throw new Exception($"AndroidManifest.xml regression guard failed - missing required token: {token}");
                }
            }
            if (xml.Contains("ca-app-pub-3940256099942544", StringComparison.Ordinal))
            {
                throw new Exception("AndroidManifest.xml regression guard failed - Google TEST AdMob App ID cannot ship to Production!");
            }
            if (BlockGridBuildConfig.AdsEnabledInRelease)
            {
                if (!xml.Contains("com.google.android.gms.ads.APPLICATION_ID", StringComparison.Ordinal) ||
                    !xml.Contains(BlockGridBuildConfig.AndroidAdMobAppId, StringComparison.Ordinal))
                {
                    throw new Exception($"AndroidManifest.xml regression guard failed - missing production AdMob APPLICATION_ID ({BlockGridBuildConfig.AndroidAdMobAppId})!");
                }
                if (xml.Contains("MobileAdsInitProvider", StringComparison.Ordinal) && xml.Contains("tools:node=\"remove\"", StringComparison.Ordinal))
                {
                    throw new Exception("AndroidManifest.xml regression guard failed - AdsEnabledInRelease=true must NOT strip MobileAdsInitProvider!");
                }
            }
            else if (!xml.Contains("MobileAdsInitProvider", StringComparison.Ordinal))
            {
                throw new Exception("AndroidManifest.xml regression guard failed - AdsEnabledInRelease=false requires MobileAdsInitProvider tools:node=\"remove\".");
            }
        }

        public static void ValidateShadersNotUrpLockedOrThrow()
        {
            string resDir = Path.GetFullPath(Path.Combine(Application.dataPath, "Resources", "Shaders"));
            if (!Directory.Exists(resDir)) return;
            foreach (string file in Directory.GetFiles(resDir, "*.shader", SearchOption.AllDirectories))
            {
                string src = File.ReadAllText(file);
                if (src.Contains("\"RenderPipeline\"=\"UniversalPipeline\"", StringComparison.Ordinal))
                {
                    throw new Exception($"Shader regression guard failed - {Path.GetFileName(file)} locks RenderPipeline=UniversalPipeline!");
                }
            }
        }

        public static void ConfigureTextureImportSettings()
        {
            string[] spriteDirs =
            {
                "Assets/Resources/Art/Tiles",
                "Assets/Resources/Art/Icons",
                "Assets/Resources/Art/UI",
                "Assets/Resources/Art"
            };
            foreach (string dir in spriteDirs)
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

            string[] iconAssets =
            {
                "Assets/Art/AppIcon/blockgrid_launcher_icon_512.png",
                "Assets/Art/AppIcon/blockgrid_adaptive_bg_432.png",
                "Assets/Art/AppIcon/blockgrid_adaptive_fg_432.png"
            };
            foreach (string path in iconAssets)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null && (!importer.isReadable || importer.npotScale != TextureImporterNPOTScale.None))
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.alphaIsTransparency = true;
                    importer.isReadable = true;
                    importer.mipmapEnabled = false;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.SaveAndReimport();
                }
            }
        }

        public static void ConfigureAndroidLauncherIconsOrThrow()
        {
            ConfigureTextureImportSettings();
            AssetDatabase.Refresh();

            var legacyTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/AppIcon/blockgrid_launcher_icon_512.png");
            var adaptiveBg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/AppIcon/blockgrid_adaptive_bg_432.png");
            var adaptiveFg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/AppIcon/blockgrid_adaptive_fg_432.png");
            if (legacyTex == null || adaptiveBg == null || adaptiveFg == null)
            {
                throw new Exception("Android launcher icon guard failed - missing Assets/Art/AppIcon/blockgrid_*.png textures!");
            }

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { legacyTex }, IconKind.Any);

            PlatformIcon[] adaptiveIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive);
            for (int i = 0; i < adaptiveIcons.Length; i++)
                adaptiveIcons[i].SetTextures(new[] { adaptiveBg, adaptiveFg });
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, adaptiveIcons);

            PlatformIcon[] roundIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Round);
            for (int i = 0; i < roundIcons.Length; i++)
                roundIcons[i].SetTexture(legacyTex);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Round, roundIcons);

            PlatformIcon[] legacyIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Legacy);
            for (int i = 0; i < legacyIcons.Length; i++)
                legacyIcons[i].SetTexture(legacyTex);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Legacy, legacyIcons);
        }

        private static void ConfigureCommonAndroidSettings(bool releaseAab)
        {
            ValidateAndroidManifestOrThrow();
            ValidateShadersNotUrpLockedOrThrow();
            BlockGridSceneBuilder.BuildFullGameScene();
            ConfigureAndroidLauncherIconsOrThrow();

            PlayerSettings.companyName = "Emperor Smart Solutions";
            PlayerSettings.productName = BlockGridBuildConfig.DisplayTitle;
            PlayerSettings.bundleVersion = BlockGridBuildConfig.AndroidVersionName;
            PlayerSettings.Android.bundleVersionCode = BlockGridBuildConfig.CurrentAndroidVersionCode;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BlockGridBuildConfig.AndroidPackageId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            EditorUserBuildSettings.buildAppBundle = releaseAab;

            string ksPath = Environment.GetEnvironmentVariable("BLOCKGRID_KEYSTORE_PATH");
            string ksPass = Environment.GetEnvironmentVariable("BLOCKGRID_KEYSTORE_PASS");
            string keyAlias = Environment.GetEnvironmentVariable("BLOCKGRID_KEY_ALIAS");
            string keyPass = Environment.GetEnvironmentVariable("BLOCKGRID_KEY_PASS");
            if (!string.IsNullOrEmpty(ksPath) && File.Exists(ksPath) && !string.IsNullOrEmpty(ksPass))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ksPath;
                PlayerSettings.Android.keystorePass = ksPass;
                PlayerSettings.Android.keyaliasName = string.IsNullOrEmpty(keyAlias) ? "blockgrid_upload" : keyAlias;
                PlayerSettings.Android.keyaliasPass = string.IsNullOrEmpty(keyPass) ? ksPass : keyPass;
            }
            else if (releaseAab)
            {
                throw new Exception("BLOCKGRID_KEYSTORE_PATH / BLOCKGRID_KEYSTORE_PASS environment variables are required for Play Store release AAB builds!");
            }
            else
            {
                PlayerSettings.Android.useCustomKeystore = false;
            }

            AssetDatabase.SaveAssets();
        }

        [MenuItem("Emperor/Block Grid Zen/Build Google Play AAB (ARM64+ARMv7 IL2CPP)")]
        public static void BuildAndroidPlayAab()
        {
            ConfigureCommonAndroidSettings(releaseAab: true);

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Android"));
            Directory.CreateDirectory(outDir);
            string outPath = Path.Combine(outDir, "BlockGridZen.aab");

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { BlockGridSceneBuilder.ScenePath },
                locationPathName = outPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            EditorUserBuildSettings.buildAppBundle = false;
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"Unity Google Play AAB build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }
            Debug.Log($"[Emperor #011] Unity 6 Google Play AAB built cleanly: {outPath} ({report.summary.totalSize / (1024f * 1024f):F2} MB)");
        }

        [MenuItem("Emperor/Block Grid Zen/Build Win64 Visual QA Runner")]
        public static void BuildWin64QaRunner()
        {
            BlockGridSceneBuilder.BuildFullGameScene();
            ConfigureTextureImportSettings();
            AssetDatabase.Refresh();

            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1080;
            PlayerSettings.defaultScreenHeight = 1920;
            PlayerSettings.resizableWindow = true;

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Win64QA"));
            Directory.CreateDirectory(outDir);
            string exePath = Path.Combine(outDir, "BlockGridQaRunner.exe");

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { BlockGridSceneBuilder.ScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"Win64 QA Runner build failed: {report.summary.result}");
            }
            Debug.Log($"[Emperor #011] Win64 QA Runner built cleanly at: {exePath}");
        }
    }
}
