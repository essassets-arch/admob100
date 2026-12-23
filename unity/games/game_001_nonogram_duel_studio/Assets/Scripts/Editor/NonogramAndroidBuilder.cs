using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Emperor.NonogramDuel.Editor
{
    /// <summary>
    /// Google Play Production Android AAB / APK & Win64 Visual QA Builder for InkClash (#001).
    /// - Enforces Unity 6 GameActivity manifest invariants + zero test-ad-ID guard + zero URP-locked shaders.
    /// - Enforces API 25+ minSdk, Auto latest targetSdk (API 35/36), IL2CPP ARM64+ARMv7, Adaptive+Legacy icons.
    /// - Injects permanent Upload Keystore strictly from environment variables (zero secrets in Git!).
    /// </summary>
    public static class NonogramAndroidBuilder
    {
        private const string ScenePath = "Assets/Scenes/NonogramDuelStudio.unity";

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
                    throw new Exception($"AndroidManifest.xml regression guard failed — missing required token: {token}");
                }
            }
            if (xml.Contains("ca-app-pub-3940256099942544", StringComparison.Ordinal))
            {
                throw new Exception("AndroidManifest.xml regression guard failed — Google TEST AdMob App ID cannot ship to Production!");
            }
            if (InkClashBuildConfig.AdsEnabledInRelease)
            {
                if (!xml.Contains("com.google.android.gms.ads.APPLICATION_ID", StringComparison.Ordinal) ||
                    !xml.Contains(InkClashBuildConfig.AndroidAdMobAppId, StringComparison.Ordinal))
                {
                    throw new Exception($"AndroidManifest.xml regression guard failed — missing production AdMob APPLICATION_ID ({InkClashBuildConfig.AndroidAdMobAppId})!");
                }
                if (xml.Contains("MobileAdsInitProvider", StringComparison.Ordinal) && xml.Contains("tools:node=\"remove\"", StringComparison.Ordinal))
                {
                    throw new Exception("AndroidManifest.xml regression guard failed — AdsEnabledInRelease=true must NOT strip MobileAdsInitProvider!");
                }
            }
            else if (!xml.Contains("MobileAdsInitProvider", StringComparison.Ordinal))
            {
                throw new Exception("AndroidManifest.xml regression guard failed — AdsEnabledInRelease=false requires MobileAdsInitProvider tools:node=\"remove\".");
            }
            ValidateSdkStackGradleOrThrow();
        }

        /// <summary>
        /// Guards the 4-SDK stack (AdMob + Unity Ads mediation, Firebase push, Firebase Google Analytics)
        /// so a template regression can never silently ship a build missing any of them.
        /// </summary>
        public static void ValidateSdkStackGradleOrThrow()
        {
            string androidDir = Path.GetFullPath(Path.Combine(Application.dataPath, "Plugins", "Android"));
            string mainTpl = File.ReadAllText(Path.Combine(androidDir, "mainTemplate.gradle"));
            string launcherTpl = File.ReadAllText(Path.Combine(androidDir, "launcherTemplate.gradle"));
            string[] mainTokens =
            {
                "com.google.android.gms:play-services-ads:",
                "com.google.android.ump:user-messaging-platform:",
                "com.unity3d.ads:unity-ads:",
                "com.google.ads.mediation:unity:",
                "com.google.firebase:firebase-bom:",
                "com.google.firebase:firebase-analytics",
                "com.google.firebase:firebase-messaging",
                "com.google.firebase:firebase-appcheck-playintegrity"
            };
            foreach (string token in mainTokens)
            {
                if (!mainTpl.Contains(token, StringComparison.Ordinal))
                    throw new Exception($"mainTemplate.gradle SDK guard failed — missing: {token}");
            }
            if (!launcherTpl.Contains("com.google.gms.google-services", StringComparison.Ordinal))
                throw new Exception("launcherTemplate.gradle SDK guard failed — google-services plugin must be applied for Firebase push + Analytics.");
            if (!File.Exists(Path.Combine(androidDir, "InkClashFirebaseAnalyticsBridge.java")))
                throw new Exception("Firebase Analytics guard failed — Assets/Plugins/Android/InkClashFirebaseAnalyticsBridge.java missing.");
            // google-services.json (Git-ignored) is enforced at build time by the SDK's ESSAndroidPushPreprocessValidator.
        }

        public static void ValidateShadersNotUrpLockedOrThrow()
        {
            string shaderDir = Path.GetFullPath(Path.Combine(Application.dataPath, "Shaders"));
            if (!Directory.Exists(shaderDir)) return;
            foreach (string file in Directory.GetFiles(shaderDir, "*.shader", SearchOption.AllDirectories))
            {
                string src = File.ReadAllText(file);
                if (src.Contains("\"RenderPipeline\"=\"UniversalPipeline\"", StringComparison.Ordinal))
                {
                    throw new Exception($"Shader regression guard failed — {Path.GetFileName(file)} locks RenderPipeline=UniversalPipeline on a Built-in pipeline project!");
                }
            }
        }

        public static void ConfigureAndroidLauncherIconsOrThrow()
        {
            AssetDatabase.Refresh();
            var legacyTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/AppIcon/inkclash_launcher_icon_512.png");
            var adaptiveBg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/AppIcon/inkclash_adaptive_bg_432.png");
            var adaptiveFg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/AppIcon/inkclash_adaptive_fg_432.png");
            if (legacyTex == null || adaptiveBg == null || adaptiveFg == null)
            {
                throw new Exception("Android launcher icon regression guard failed — missing Assets/Art/AppIcon/inkclash_*.png textures!");
            }

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { legacyTex }, IconKind.Any);

            PlatformIcon[] adaptiveIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive);
            for (int i = 0; i < adaptiveIcons.Length; i++)
            {
                adaptiveIcons[i].SetTextures(new[] { adaptiveBg, adaptiveFg });
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, adaptiveIcons);

            PlatformIcon[] roundIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Round);
            for (int i = 0; i < roundIcons.Length; i++)
            {
                roundIcons[i].SetTexture(legacyTex);
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Round, roundIcons);

            PlatformIcon[] legacyIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Legacy);
            for (int i = 0; i < legacyIcons.Length; i++)
            {
                legacyIcons[i].SetTexture(legacyTex);
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Legacy, legacyIcons);
        }

        private static void ConfigureCommonAndroidSettings(bool releaseAab)
        {
            ValidateAndroidManifestOrThrow();
            ValidateShadersNotUrpLockedOrThrow();
            ConfigureAndroidLauncherIconsOrThrow();

            NonogramStudioSceneBuilder.BuildFullGameScene();

            PlayerSettings.companyName = "Emperor Smart Solutions";
            PlayerSettings.productName = "InkClash";
            PlayerSettings.bundleVersion = InkClashBuildConfig.AndroidVersionName;
            PlayerSettings.Android.bundleVersionCode = InkClashBuildConfig.CurrentAndroidVersionCode;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.emperorsmartsolutions.nonogramduelstudio");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            EditorUserBuildSettings.buildAppBundle = releaseAab;

            string ksPath = Environment.GetEnvironmentVariable("NONOGRAM_KEYSTORE_PATH");
            string ksPass = Environment.GetEnvironmentVariable("NONOGRAM_KEYSTORE_PASS");
            string keyAlias = Environment.GetEnvironmentVariable("NONOGRAM_KEY_ALIAS");
            string keyPass = Environment.GetEnvironmentVariable("NONOGRAM_KEY_PASS");
            if (!string.IsNullOrEmpty(ksPath) && File.Exists(ksPath) && !string.IsNullOrEmpty(ksPass))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ksPath;
                PlayerSettings.Android.keystorePass = ksPass;
                PlayerSettings.Android.keyaliasName = string.IsNullOrEmpty(keyAlias) ? "nonogram_upload" : keyAlias;
                PlayerSettings.Android.keyaliasPass = string.IsNullOrEmpty(keyPass) ? ksPass : keyPass;
            }
            else if (releaseAab)
            {
                throw new Exception("NONOGRAM_KEYSTORE_PATH / NONOGRAM_KEYSTORE_PASS environment variables are required for Play Store release AAB builds!");
            }
            else
            {
                PlayerSettings.Android.useCustomKeystore = false;
            }

            AssetDatabase.SaveAssets();
        }

        [MenuItem("Emperor/Build Android APK (ARM64 IL2CPP)")]
        public static void BuildAndroidApk()
        {
            ConfigureCommonAndroidSettings(releaseAab: false);

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Android"));
            Directory.CreateDirectory(outDir);
            string outPath = Path.Combine(outDir, "InkClash.apk");

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"Unity Android APK build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }
            Debug.Log($"[Emperor #001] Unity 6 Android APK built cleanly: {outPath} ({report.summary.totalSize / (1024f * 1024f):F2} MB)");
        }

        [MenuItem("Emperor/Build Google Play AAB (ARM64 IL2CPP)")]
        public static void BuildAndroidPlayAab()
        {
            ConfigureCommonAndroidSettings(releaseAab: true);

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Android"));
            Directory.CreateDirectory(outDir);
            string outPath = Path.Combine(outDir, "InkClash.aab");

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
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
            Debug.Log($"[Emperor #001] Unity 6 Google Play AAB built cleanly: {outPath} ({report.summary.totalSize / (1024f * 1024f):F2} MB)");
        }

        [MenuItem("Emperor/Build Win64 Visual QA Runner")]
        public static void BuildWin64QaRunner()
        {
            NonogramStudioSceneBuilder.BuildFullGameScene();
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Win64QA"));
            Directory.CreateDirectory(outDir);
            string exePath = Path.Combine(outDir, "InkClashQaRunner.exe");
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"Win64 QA Runner build failed: {report.summary.result}");
            }
            Debug.Log($"[Emperor #001] Win64 QA Runner built cleanly at: {exePath}");
        }
    }
}
