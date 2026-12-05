using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Emperor.Core.Editor
{
    /// <summary>
    /// Universal Play Store & Unity 6 Compliance Gate shipped inside com.emperorsmartsolutions.core.
    /// Automatically protects every independent ESS game repo (Flipora, Carrom, Nonogram, #001..#100)
    /// against broken Unity 6 GameActivity manifests, missing AdMob Application IDs, and DefaultCompany package IDs.
    /// </summary>
    public sealed class EssSdkComplianceValidator : IPreprocessBuildWithReport
    {
        public int callbackOrder => 10;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report == null || report.summary.platform != BuildTarget.Android) return;
            var errors = CollectAndroidComplianceErrors(isReleaseBuild: !EditorUserBuildSettings.development);
            if (errors.Count > 0)
            {
                throw new BuildFailedException(
                    "[ESS Compliance Gate] Android build blocked due to Play Store / AdMob compliance errors:\n- " +
                    string.Join("\n- ", errors));
            }
        }

        [MenuItem("ESS/Validate Platform & AdMob Readiness")]
        public static void RunInteractiveAudit()
        {
            var errors = CollectAndroidComplianceErrors(isReleaseBuild: false);
            if (errors.Count == 0)
            {
                Debug.Log("[ESS Compliance Gate] PASSED — Unity 6 GameActivity manifest, AdMob Gradle deps, and Android Package ID are compliant.");
            }
            else
            {
                Debug.LogError("[ESS Compliance Gate] FAILED:\n- " + string.Join("\n- ", errors));
            }
        }

        public static List<string> CollectAndroidComplianceErrors(bool isReleaseBuild)
        {
            var errors = new List<string>();
            string pkgId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) ?? "";
            if (string.IsNullOrWhiteSpace(pkgId) || pkgId.Contains("DefaultCompany") || pkgId.Contains("urp_2d"))
            {
                errors.Add($"Invalid Android Package ID '{pkgId}'. Set a unique studio ID (e.g. com.emperorsmartsolutions.<game>).");
            }

            string manifestPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Plugins", "Android", "AndroidManifest.xml"));
            if (!File.Exists(manifestPath))
            {
                errors.Add($"Missing custom AndroidManifest.xml at '{manifestPath}'.");
            }
            else
            {
                string xml = File.ReadAllText(manifestPath);
                if (xml.Contains("UnityPlayerGameActivity"))
                {
                    string[] requiredGameActivityTokens =
                    {
                        "android:theme=\"@style/BaseUnityGameActivityTheme\"",
                        "android:name=\"android.app.lib_name\"",
                        "android:value=\"game\"",
                        "android:name=\"unityplayer.UnityActivity\"",
                        "android:hardwareAccelerated=\"true\""
                    };
                    foreach (string token in requiredGameActivityTokens)
                    {
                        if (!xml.Contains(token))
                        {
                            errors.Add($"Unity 6 GameActivity AndroidManifest.xml missing required token: {token}");
                        }
                    }
                }

                bool explicitAdsOff = xml.Contains("MobileAdsInitProvider") && xml.Contains("tools:node=\"remove\"");
                if (!explicitAdsOff && !xml.Contains("com.google.android.gms.ads.APPLICATION_ID"))
                {
                    errors.Add("AndroidManifest.xml missing com.google.android.gms.ads.APPLICATION_ID meta-data (or explicit MobileAdsInitProvider tools:node=\"remove\" for ads-off builds).");
                }
                else if (isReleaseBuild && xml.Contains("ca-app-pub-3940256099942544~"))
                {
                    Debug.LogWarning("[ESS Compliance Gate] AndroidManifest.xml currently uses Google Test AdMob App ID. Replace with your production App ID before Play Store submission.");
                }
            }

            string gradlePath = Path.GetFullPath(Path.Combine(Application.dataPath, "Plugins", "Android", "mainTemplate.gradle"));
            if (!File.Exists(gradlePath))
            {
                errors.Add($"Missing mainTemplate.gradle at '{gradlePath}' (needed for play-services-ads & user-messaging-platform).");
            }
            else
            {
                string gradle = File.ReadAllText(gradlePath);
                if (!gradle.Contains("play-services-ads"))
                    errors.Add("mainTemplate.gradle missing com.google.android.gms:play-services-ads dependency.");
                if (!gradle.Contains("user-messaging-platform"))
                    errors.Add("mainTemplate.gradle missing com.google.android.ump:user-messaging-platform dependency.");
                if (!gradle.Contains("common.gradle"))
                    errors.Add("mainTemplate.gradle missing `apply from: '../shared/common.gradle'` (causes Unity 6 Swappy CXX1212 build failure).");
            }

            return errors;
        }
    }
}
