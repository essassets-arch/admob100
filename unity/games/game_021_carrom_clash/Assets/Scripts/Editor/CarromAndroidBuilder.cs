using System;
using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Emperor.CarromClash.Editor
{
    /// <summary>
    /// Google Play Production Android Builder for Carrom Clash (`com.emperorsmartsolutions.carromclash`).
    /// - Builds signed 16KB-aligned `.aab` (Google Play Production) AND `.apk` (direct device QA).
    /// - Enforces API 25+ minSdk, Auto latest targetSdk (API 35/36), IL2CPP ARM64+ARMv7.
    /// - Injects permanent Upload Keystore strictly from environment variables (zero secrets in Git!).
    /// </summary>
    public static class CarromAndroidBuilder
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
                "android:hardwareAccelerated=\"true\"",
                "com.google.android.gms.ads.APPLICATION_ID",
                "ca-app-pub-9242941777849545~8872725952",
                "android.permission.POST_NOTIFICATIONS",
                "firebase_messaging_installation_id_enabled",
                "ess_carrom_alerts",
                "com.ess.notifications.ESSFirebaseMessagingService"
            };
            foreach (string token in requiredTokens)
            {
                if (!xml.Contains(token, StringComparison.Ordinal))
                {
                    throw new Exception($"AndroidManifest.xml regression guard failed — missing required token: {token}");
                }
            }
        }

        public static void ValidateShadersNotUrpLockedOrThrow()
        {
            string shaderDir = Path.GetFullPath(Path.Combine(Application.dataPath, "Resources", "Shaders"));
            if (!Directory.Exists(shaderDir))
            {
                throw new Exception($"Missing Resources/Shaders directory at {shaderDir}");
            }
            foreach (string file in Directory.GetFiles(shaderDir, "*.shader"))
            {
                string src = File.ReadAllText(file);
                if (src.Contains("\"RenderPipeline\"=\"UniversalPipeline\"", StringComparison.Ordinal))
                {
                    throw new Exception($"Shader regression guard failed — {Path.GetFileName(file)} locks RenderPipeline=UniversalPipeline on a Built-in pipeline project (causes #FF00FF magenta on Android)!");
                }
            }
        }

        public static void ConfigureAndroidLauncherIconsOrThrow()
        {
            AssetDatabase.Refresh();
            var legacyTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/AppIcon/carrom_launcher_icon_512.png");
            var adaptiveBg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/AppIcon/carrom_adaptive_bg_432.png");
            var adaptiveFg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/AppIcon/carrom_adaptive_fg_432.png");
            if (legacyTex == null || adaptiveBg == null || adaptiveFg == null)
            {
                throw new Exception("Android launcher icon regression guard failed — missing Assets/Art/AppIcon/*.png textures (would ship default Unity cube icon)!");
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

        public static void ValidateFirebaseConfigOrThrow()
        {
            string androidDir = Path.GetFullPath(Path.Combine(Application.dataPath, "Plugins", "Android"));
            string googleServicesPath = Path.Combine(androidDir, "google-services.json");
            if (!File.Exists(googleServicesPath))
            {
                string vaultBackup = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".ess-vault", "push-firebase", "per-game", "carrom_clash", "google-services.json");
                if (File.Exists(vaultBackup))
                {
                    File.Copy(vaultBackup, googleServicesPath, overwrite: true);
                }
            }
            if (!File.Exists(googleServicesPath))
            {
                throw new Exception($"Missing Firebase google-services.json at {googleServicesPath}");
            }

            string gsJson = File.ReadAllText(googleServicesPath);
            if (!gsJson.Contains("\"com.emperorsmartsolutions.carromclash\"", StringComparison.Ordinal))
            {
                throw new Exception("google-services.json package_name mismatch — expected com.emperorsmartsolutions.carromclash");
            }
            if (!gsJson.Contains("\"ess-multigame-notifications\"", StringComparison.Ordinal) ||
                !gsJson.Contains("\"1:403886749307:android:ee1e52da3229272296d4de\"", StringComparison.Ordinal))
            {
                throw new Exception("google-services.json must target central ESS-MULTIGAME-NOTIFICATIONS app 1:403886749307:android:ee1e52da3229272296d4de.");
            }

            string baseTpl = Path.Combine(androidDir, "baseProjectTemplate.gradle");
            string launcherTpl = Path.Combine(androidDir, "launcherTemplate.gradle");
            string mainTpl = Path.Combine(androidDir, "mainTemplate.gradle");
            if (!File.Exists(baseTpl) || !File.ReadAllText(baseTpl).Contains("com.google.gms.google-services", StringComparison.Ordinal))
            {
                throw new Exception("baseProjectTemplate.gradle missing com.google.gms.google-services plugin declaration.");
            }
            if (!File.Exists(launcherTpl) || !File.ReadAllText(launcherTpl).Contains("com.google.gms.google-services", StringComparison.Ordinal))
            {
                throw new Exception("launcherTemplate.gradle missing apply plugin: 'com.google.gms.google-services'.");
            }
            string mainTxt = File.Exists(mainTpl) ? File.ReadAllText(mainTpl) : string.Empty;
            if (!mainTxt.Contains("firebase-analytics", StringComparison.Ordinal) ||
                !mainTxt.Contains("firebase-messaging", StringComparison.Ordinal) ||
                !mainTxt.Contains("firebase-appcheck-playintegrity", StringComparison.Ordinal))
            {
                throw new Exception("mainTemplate.gradle must declare firebase-analytics, firebase-messaging, and firebase-appcheck-playintegrity.");
            }
            if (mainTxt.Contains("com.unity3d.ads:unity-ads", StringComparison.Ordinal) ||
                mainTxt.Contains("com.google.ads.mediation:unity", StringComparison.Ordinal))
            {
                throw new Exception("mainTemplate.gradle must NOT declare Unity Ads SDK or mediation adapter.");
            }
            if (!mainTxt.Contains("com.google.ads.mediation:facebook:6.22.1.0", StringComparison.Ordinal))
            {
                throw new Exception("mainTemplate.gradle must declare com.google.ads.mediation:facebook:6.22.1.0 for Meta Audience Network Bidding Mediation.");
            }
            if (!mainTxt.Contains("com.google.android.play:app-update", StringComparison.Ordinal))
            {
                throw new Exception("mainTemplate.gradle must declare com.google.android.play:app-update for mandatory Play updates.");
            }
        }

        private static void ConfigureCommonAndroidSettings(bool releaseAab)
        {
            ValidateAndroidManifestOrThrow();
            ValidateFirebaseConfigOrThrow();
            ValidateShadersNotUrpLockedOrThrow();
            ConfigureAndroidLauncherIconsOrThrow();
            CarromSceneBuilder.EnsureTabletop3DMaterials();

            if (!File.Exists(CarromSceneBuilder.ScenePath))
            {
                CarromSceneBuilder.BuildFullScene();
            }

            PlayerSettings.companyName = "Emperor Smart Solutions";
            PlayerSettings.productName = "Carrom Clash";
            PlayerSettings.bundleVersion = "1.0.42";
            PlayerSettings.Android.bundleVersionCode = 44;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.emperorsmartsolutions.carromclash");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            EditorUserBuildSettings.buildAppBundle = releaseAab;

            // Optional Production Keystore signing via env vars (mandatory for Play Store AAB upload)
            string ksPath = Environment.GetEnvironmentVariable("CARROM_KEYSTORE_PATH");
            string ksPass = Environment.GetEnvironmentVariable("CARROM_KEYSTORE_PASS");
            string keyAlias = Environment.GetEnvironmentVariable("CARROM_KEY_ALIAS");
            string keyPass = Environment.GetEnvironmentVariable("CARROM_KEY_PASS");
            if (!string.IsNullOrEmpty(ksPath) && File.Exists(ksPath) && !string.IsNullOrEmpty(ksPass))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ksPath;
                PlayerSettings.Android.keystorePass = ksPass;
                PlayerSettings.Android.keyaliasName = string.IsNullOrEmpty(keyAlias) ? "carrom_upload" : keyAlias;
                PlayerSettings.Android.keyaliasPass = string.IsNullOrEmpty(keyPass) ? ksPass : keyPass;
            }
            else if (releaseAab)
            {
                Debug.LogWarning("[CarromClash] Building AAB without CARROM_KEYSTORE_PATH env var — debug keystore will be used.");
                PlayerSettings.Android.useCustomKeystore = false;
            }
            else
            {
                PlayerSettings.Android.useCustomKeystore = false;
            }

            AssetDatabase.SaveAssets();
        }

        [MenuItem("Emperor/Carrom Clash/Build Android Play Store AAB")]
        public static void BuildAndroidAab()
        {
            ConfigureCommonAndroidSettings(releaseAab: true);

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Android"));
            Directory.CreateDirectory(outDir);
            string aabPath = Path.Combine(outDir, "CarromClash.aab");

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { CarromSceneBuilder.ScenePath },
                locationPathName = aabPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"Unity Android AAB build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }
            Debug.Log($"[CarromClash] Google Play AAB built cleanly at: {aabPath}");
        }

        [MenuItem("Emperor/Carrom Clash/Build Android IL2CPP APK")]
        public static void BuildAndroidApk()
        {
            ConfigureCommonAndroidSettings(releaseAab: false);

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Android"));
            Directory.CreateDirectory(outDir);
            string apkPath = Path.Combine(outDir, "CarromClash.apk");

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { CarromSceneBuilder.ScenePath },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"Unity Android APK build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }
            Debug.Log($"[CarromClash] Android IL2CPP APK built cleanly at: {apkPath}");
        }

        [MenuItem("Emperor/Carrom Clash/Build Win64 Visual QA Runner")]
        public static void BuildWin64QaRunner()
        {
            CarromSceneBuilder.EnsureTabletop3DMaterials();
            if (!File.Exists(CarromSceneBuilder.ScenePath)) CarromSceneBuilder.BuildFullScene();
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Win64QA"));
            Directory.CreateDirectory(outDir);
            string exePath = Path.Combine(outDir, "CarromQaRunner.exe");
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { CarromSceneBuilder.ScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"Win64 QA Runner build failed: {report.summary.result}");
            }
            Debug.Log($"[CarromClash] Win64 QA Runner built cleanly at: {exePath}");
        }
    }

    /// <summary>
    /// Copies gitignored `Assets/Plugins/Android/google-services.json` into the generated
    /// `:launcher` Gradle module and asserts Unity 6 emitted the Firebase Analytics Gradle templates.
    /// </summary>
    public sealed class CarromFirebaseGradlePostProcessor : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 10;

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            if (string.IsNullOrEmpty(unityLibraryPath)) return;
            string gradleRoot = Directory.GetParent(unityLibraryPath)?.FullName;
            if (string.IsNullOrEmpty(gradleRoot)) return;

            string launcherDir = Path.Combine(gradleRoot, "launcher");
            if (!Directory.Exists(launcherDir))
            {
                throw new BuildFailedException($"Expected Unity Android :launcher directory at {launcherDir}");
            }

            CarromAndroidBuilder.ValidateFirebaseConfigOrThrow();
            string srcConfig = Path.GetFullPath(Path.Combine(Application.dataPath, "Plugins", "Android", "google-services.json"));
            string dstConfig = Path.Combine(launcherDir, "google-services.json");
            File.Copy(srcConfig, dstConfig, overwrite: true);

            // Unity 6 forces android:hardwareAccelerated="false" on UnityPlayerGameActivity inside unityLibrary/src/main/AndroidManifest.xml,
            // overriding <application android:hardwareAccelerated="true"> and forcing slow software rasterization for AdMob/Unity Banner WebViews.
            string libManifest = Path.Combine(unityLibraryPath, "src", "main", "AndroidManifest.xml");
            if (File.Exists(libManifest))
            {
                string libXml = File.ReadAllText(libManifest);
                if (libXml.Contains("android:hardwareAccelerated=\"false\"", StringComparison.Ordinal))
                {
                    libXml = libXml.Replace("android:hardwareAccelerated=\"false\"", "android:hardwareAccelerated=\"true\"", StringComparison.Ordinal);
                    File.WriteAllText(libManifest, libXml, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                    Debug.Log("[CarromClash] Restored android:hardwareAccelerated=\"true\" on UnityPlayerGameActivity in unityLibrary manifest.");
                }
            }

            string rootGradle = Path.Combine(gradleRoot, "build.gradle");
            string launcherGradle = Path.Combine(launcherDir, "build.gradle");
            if (!File.Exists(rootGradle) || !File.ReadAllText(rootGradle).Contains("com.google.gms.google-services", StringComparison.Ordinal))
            {
                throw new BuildFailedException($"Generated {rootGradle} is missing com.google.gms.google-services — check baseProjectTemplate.gradle.");
            }
            if (!File.Exists(launcherGradle) || !File.ReadAllText(launcherGradle).Contains("com.google.gms.google-services", StringComparison.Ordinal))
            {
                throw new BuildFailedException($"Generated {launcherGradle} is missing apply plugin: 'com.google.gms.google-services' — check launcherTemplate.gradle.");
            }
        }
    }
}
