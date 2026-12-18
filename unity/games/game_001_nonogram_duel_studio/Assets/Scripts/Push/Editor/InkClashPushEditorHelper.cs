using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Emperor.NonogramDuel;
using Emperor.NonogramDuel.Editor;
using ESS.MultiGameNotifications.Core;
using ESS.MultiGameNotifications.Editor;
using ESS.MultiGameNotifications.Utilities;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ESS.GamePush.Editor
{
    /// <summary>
    /// InkClash ESS Push Integration Helper (v1.1.0):
    /// - Maintains non-secret `Assets/Resources/ESSNotificationSettings.asset` so SDK build-time hooks
    ///   (`ESSAndroidPushPreprocessValidator` &amp; `ESSAndroidGradlePostprocessor`) automatically validate
    ///   and copy `Assets/Plugins/Android/google-services.json` into Gradle `:launcher`.
    /// - Runs BOTH InkClash's existing `NonogramAndroidBuilder` guards AND `ESSNotificationValidator`
    ///   plus InkClash brand audio / channel preservation checks.
    /// - Builds an isolated debug-signed Development Android APK (`Builds/Android/InkClash_Push_Dev.apk`)
    ///   without altering release keystore settings, production AABs, or gameplay scenes.
    /// </summary>
    public static class InkClashPushEditorHelper
    {
        private const string AssetPath = "Assets/Resources/ESSNotificationSettings.asset";
        private const string ScenePath = "Assets/Scenes/NonogramDuelStudio.unity";

        public static ESSNotificationSettings EnsureSettingsAsset()
        {
            Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "Resources")));
            ESSNotificationSettings asset = AssetDatabase.LoadAssetAtPath<ESSNotificationSettings>(AssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<ESSNotificationSettings>();
                AssetDatabase.CreateAsset(asset, AssetPath);
            }

            asset.GameDisplayName = "InkClash: Nonogram Duel";
            asset.ExpectedPackageName = "com.emperorsmartsolutions.nonogramduelstudio";
            asset.ExpectedFirebaseProjectId = "ess-multigame-notifications";
            asset.ExpectedFirebaseAppId = "1:403886749307:android:23ab97e7aa02b11c96d4de";
            asset.BackendBaseUrl = "https://push-api.emperorsmartsolutions.com";
            asset.RegistrationEndpointPath = "/api/v1/installations/register";
            asset.RevocationEndpointPath = "/api/v1/installations/revoke";
            asset.TelemetryEndpointPath = "/api/v1/events/ingest";
            asset.AllowCleartextHttpInDevBuilds = false;
            asset.EnableNotifications = true;
            asset.EnableBackendRegistration = true;
            asset.EnableTelemetryReporting = true;
            asset.EnableDebugLogging = false;
            asset.ProviderPreference = ESSPushProviderPreference.NativeAndroidFidBridge;
            asset.EnablePlayIntegrityAppCheck = true;
            asset.AllowDebugAppCheckInDevBuilds = false;
            asset.PermissionPromptMode = ESSPermissionPromptMode.PromptOnceOnFirstInit;
            asset.DefaultChannelId = "emperor_duel_alerts";
            asset.DefaultChannelName = "InkClash Alerts";
            asset.DefaultChannelDescription = "Daily rewards, events, and updates for InkClash: Nonogram Duel.";
            asset.AllowedDeepLinkSchemes = new[] { "essgame", "inkclash", "https" };
            asset.ReservedNonPushDeepLinkPrefixes = new[] { "carromclash://oauth" };

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return asset;
        }

        [MenuItem("Emperor/InkClash/Validate ESS Push Setup")]
        public static void ValidatePushSetupOrThrow()
        {
            ESSNotificationSettings settings = EnsureSettingsAsset();

            // 1. Existing InkClash AdMob / Unity 6 GameActivity / Shader regression guards
            NonogramAndroidBuilder.ValidateAndroidManifestOrThrow();
            NonogramAndroidBuilder.ValidateShadersNotUrpLockedOrThrow();

            // 2. Preserve InkClash branded notification audio & deep-link post-processor
            string brandAudioWav = Path.GetFullPath(Path.Combine(
                Application.dataPath, "Plugins", "Android", "InkClashBrandAudio.androidlib", "res", "raw", "brand_notify.wav"));
            if (!File.Exists(brandAudioWav))
            {
                throw new Exception($"InkClash brand audio missing: {brandAudioWav}");
            }

            string androidPostProcess = Path.GetFullPath(Path.Combine(
                Application.dataPath, "Scripts", "Editor", "InkClashAndroidPostProcess.cs"));
            if (!File.Exists(androidPostProcess))
            {
                throw new Exception($"InkClashAndroidPostProcess.cs missing: {androidPostProcess}");
            }

            // 3. Shared ESS.MultiGameNotifications v1.1.0 project setup validation (strict release mode check too)
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string androidPkg = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            ESSValidationReport report = ESSNotificationValidator.ValidateProjectSetup(
                settings,
                projectRoot,
                androidPkg,
                isReleaseBuild: true);

            foreach (ESSValidationIssue issue in report.Issues)
            {
                Debug.Log($"[InkClashPush] [{issue.Severity}] [{issue.Code}] {issue.Message}");
            }

            if (report.HasErrors)
            {
                string errs = string.Join("; ", report.Issues
                    .Where(i => i.Severity == ESSValidationSeverity.Error)
                    .Select(i => $"{i.Code}: {i.Message}"));
                throw new Exception($"InkClash ESS push setup validation failed: {errs}");
            }

            Debug.Log("[InkClashPush] PASS: InkClash push setup, AdMob manifest guards, brand audio, and release checks verified cleanly.");
        }

        [MenuItem("Emperor/InkClash/Build ESS Push Development APK")]
        public static void BuildPushDevelopmentApk()
        {
            ValidatePushSetupOrThrow();

            bool prevUseCustomKeystore = PlayerSettings.Android.useCustomKeystore;
            AndroidArchitecture prevArch = PlayerSettings.Android.targetArchitectures;
            string prevBundleVersion = PlayerSettings.bundleVersion;
            int prevVersionCode = PlayerSettings.Android.bundleVersionCode;
            bool prevBuildAab = EditorUserBuildSettings.buildAppBundle;
            bool prevDev = EditorUserBuildSettings.development;

            string overrideAssetPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Resources", "ess_pilot_dev_override.json"));
            string overrideMetaPath = overrideAssetPath + ".meta";
            bool wroteDevOverride = false;

            try
            {
                string qaTunnelUrl = Environment.GetEnvironmentVariable("ESS_PILOT_BACKEND_URL");
                string qaDevToken = Environment.GetEnvironmentVariable("ESS_PILOT_DEV_ATTESTATION");
                if (!string.IsNullOrWhiteSpace(qaTunnelUrl) &&
                    qaTunnelUrl.Trim().StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    var fields = new Dictionary<string, object>
                    {
                        ["backendBaseUrl"] = qaTunnelUrl.Trim(),
                        ["devAttestationToken"] = (qaDevToken ?? string.Empty).Trim()
                    };
                    File.WriteAllText(overrideAssetPath, ESSJsonCodec.SerializeObject(fields));
                    wroteDevOverride = true;
                    AssetDatabase.Refresh();
                    Debug.Log($"[InkClashPush] Injected ephemeral DEV-only HTTPS backend config ({qaTunnelUrl.Trim()}) for Development APK QA.");
                }

                PlayerSettings.bundleVersion = InkClashBuildConfig.AndroidVersionName;
                PlayerSettings.Android.bundleVersionCode = InkClashBuildConfig.CurrentAndroidVersionCode;
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.Android.useCustomKeystore = false; // Debug-signed Dev APK only (restored in finally)
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.development = true;

                string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Android"));
                Directory.CreateDirectory(outDir);
                string outPath = Path.Combine(outDir, "InkClash_Push_Dev.apk");

                var opts = new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = outPath,
                    target = BuildTarget.Android,
                    options = BuildOptions.Development
                };

                BuildReport report = BuildPipeline.BuildPlayer(opts);
                if (report.summary.result != BuildResult.Succeeded)
                {
                    throw new Exception(
                        $"InkClash Push Dev APK build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
                }

                Debug.Log(
                    $"[InkClashPush] SUCCESS: Built Development APK at {outPath} ({report.summary.totalSize / (1024f * 1024f):F2} MB)");
            }
            finally
            {
                if (wroteDevOverride)
                {
                    if (File.Exists(overrideAssetPath)) File.Delete(overrideAssetPath);
                    if (File.Exists(overrideMetaPath)) File.Delete(overrideMetaPath);
                    AssetDatabase.Refresh();
                }

                PlayerSettings.bundleVersion = prevBundleVersion;
                PlayerSettings.Android.bundleVersionCode = prevVersionCode;
                PlayerSettings.Android.useCustomKeystore = prevUseCustomKeystore;
                PlayerSettings.Android.targetArchitectures = prevArch;
                EditorUserBuildSettings.buildAppBundle = prevBuildAab;
                EditorUserBuildSettings.development = prevDev;
                AssetDatabase.SaveAssets();
            }
        }
    }
}
