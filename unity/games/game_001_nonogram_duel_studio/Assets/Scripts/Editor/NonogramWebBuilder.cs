using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Emperor.NonogramDuel.Editor
{
    /// <summary>
    /// Mobile Safari / iPhone-Optimized Unity 6.3 WebGL Builder for #001 Nonogram Duel Studio.
    /// Uses Gzip compression (required over local Wi-Fi HTTP on iOS Safari — Brotli requires HTTPS),
    /// 64 MB initial Wasm heap + Geometric growth (prevents iOS Safari Gigacage OOM),
    /// and Splash Screen OFF.
    /// </summary>
    public static class NonogramWebBuilder
    {
        private const string ScenePath = "Assets/Scenes/NonogramDuelStudio.unity";

        [MenuItem("Emperor/Build WebGL for iPhone Safari")]
        public static void BuildWebGlForIphone()
        {
            if (!File.Exists(ScenePath))
            {
                NonogramStudioSceneBuilder.BuildFullGameScene();
            }

            // Apply iOS Safari HTTP-safe WebGL release settings (verified against Unity 6000.3 API)
            PlayerSettings.companyName = "Emperor Smart Solutions";
            PlayerSettings.productName = "InkClash";
            PlayerSettings.bundleVersion = "2.1.0";
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;

            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.initialMemorySize = 64;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
            PlayerSettings.WebGL.template = "APPLICATION:Minimal";

            AssetDatabase.SaveAssets();

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "WebGL"));
            if (Directory.Exists(outDir)) Directory.Delete(outDir, recursive: true);
            Directory.CreateDirectory(outDir);

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"Unity WebGL build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }
            Debug.Log($"[Emperor #001] Unity 6.3 WebGL (iPhone Safari Gzip) built cleanly at: {outDir} ({report.summary.totalSize / (1024f * 1024f):F2} MB)");
        }
    }
}
