using System;
using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace Emperor.BlockGridZen.Editor
{
    /// <summary>
    /// Android Gradle Post-Build Processor for Block Grid Zen (#011).
    /// Restores `android:hardwareAccelerated="true"` on `UnityPlayerGameActivity` inside
    /// `unityLibrary/src/main/AndroidManifest.xml` so Google AdMob and Unity Ads WebViews
    /// render with full GPU hardware acceleration. Runs after `ESSAndroidGradlePostprocessor` (order 20).
    /// </summary>
    public sealed class BlockGridAndroidPostProcess : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 50;

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            string manifestPath = Path.Combine(unityLibraryPath, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifestPath))
            {
                return;
            }

            string xml = File.ReadAllText(manifestPath);
            if (!xml.Contains("android:hardwareAccelerated=\"false\"", StringComparison.Ordinal))
            {
                return;
            }

            string updated = xml.Replace(
                "android:hardwareAccelerated=\"false\"",
                "android:hardwareAccelerated=\"true\"",
                StringComparison.Ordinal);

            File.WriteAllText(manifestPath, updated, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            Debug.Log("[BlockGrid Android] Restored android:hardwareAccelerated=\"true\" on UnityPlayerGameActivity in unityLibrary manifest.");
        }
    }
}
