using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Emperor.NonogramDuel.Editor
{
    /// <summary>
    /// Headless & Menu Android APK / Google Play AAB Builder for #001 Nonogram Duel Studio.
    /// </summary>
    public static class NonogramAndroidBuilder
    {
        private const string ScenePath = "Assets/Scenes/NonogramDuelStudio.unity";

        [MenuItem("Emperor/Build Android APK (ARM64 IL2CPP)")]
        public static void BuildAndroidApk()
        {
            if (!File.Exists(ScenePath))
            {
                NonogramStudioSceneBuilder.BuildFullGameScene();
            }

            EditorUserBuildSettings.buildAppBundle = false;
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Android"));
            Directory.CreateDirectory(outDir);
            string outPath = Path.Combine(outDir, "inkclash-unity6-v2.1.0.apk");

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
            if (!File.Exists(ScenePath))
            {
                NonogramStudioSceneBuilder.BuildFullGameScene();
            }

            EditorUserBuildSettings.buildAppBundle = true;
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Android"));
            Directory.CreateDirectory(outDir);
            string outPath = Path.Combine(outDir, "inkclash-unity6-v2.1.0.aab");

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
    }
}
