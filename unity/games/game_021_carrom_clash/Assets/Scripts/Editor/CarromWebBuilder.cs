using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Emperor.CarromClash.Editor
{
    /// <summary>
    /// Mobile Safari / iPhone-Optimized Unity 6.3 WebGL Builder for Carrom Clash.
    /// Uses Gzip compression (HTTP-safe over local Wi-Fi on iOS Safari), 64 MB initial Wasm heap
    /// + Geometric memory growth, and Splash Screen OFF.
    /// </summary>
    public static class CarromWebBuilder
    {
        [MenuItem("Emperor/Carrom Clash/Build WebGL for iPhone Safari")]
        public static void BuildWebGlForIphone()
        {
            if (!File.Exists(CarromSceneBuilder.ScenePath))
            {
                CarromSceneBuilder.BuildFullScene();
            }

            PlayerSettings.companyName = "Emperor Smart Solutions";
            PlayerSettings.productName = "Carrom Clash";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;

            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.initialMemorySize = 64;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
            PlayerSettings.WebGL.template = "PROJECT:CarromMobile";
            UnityEditor.WebGL.UserBuildSettings.codeOptimization = UnityEditor.WebGL.WasmCodeOptimization.RuntimeSpeedLTO;

            AssetDatabase.SaveAssets();

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "WebGL"));
            if (Directory.Exists(outDir)) Directory.Delete(outDir, recursive: true);
            Directory.CreateDirectory(outDir);

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { CarromSceneBuilder.ScenePath },
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"Unity WebGL build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }
            Debug.Log($"[CarromClash] Unity 6.3 WebGL built cleanly at: {outDir} ({report.summary.totalSize / (1024f * 1024f):F2} MB)");
        }
    }
}
