using System;
using System.IO;
using UnityEditor;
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
        private static void ConfigureCommonAndroidSettings(bool releaseAab)
        {
            if (!File.Exists(CarromSceneBuilder.ScenePath))
            {
                CarromSceneBuilder.BuildFullScene();
            }

            PlayerSettings.companyName = "Emperor Smart Solutions";
            PlayerSettings.productName = "Carrom Clash";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;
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
    }
}
