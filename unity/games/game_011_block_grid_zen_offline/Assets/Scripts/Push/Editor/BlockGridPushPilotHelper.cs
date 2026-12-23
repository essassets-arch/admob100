using System;
using System.IO;
using System.Linq;
using Emperor.BlockGridZen.Editor;
using ESS.MultiGameNotifications.Core;
using ESS.MultiGameNotifications.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Emperor.BlockGridZen.Push.Editor
{
    /// <summary>
    /// Phase D Pilot Helper for Block Grid Zen:
    /// - Creates/updates non-secret `Assets/Resources/ESSNotificationSettings.asset`.
    /// - Runs BOTH BlockGridAndroidBuilder manifest guards AND ESSNotificationValidator checks.
    /// - Builds an isolated Development Android APK (`Builds/Android/BlockGridZen_PushPilot_Dev.apk`)
    ///   without touching release keystores, production AABs, or gameplay scenes.
    /// </summary>
    public static class BlockGridPushPilotHelper
    {
        private const string AssetPath             = "Assets/Resources/ESSNotificationSettings.asset";
        private const string GameDisplayName       = "Block Grid Zen";
        private const string ExpectedPackageName   = "com.emperorsmartsolutions.block_grid_zen_offline";
        private const string ExpectedFirebaseAppId = "1:403886749307:android:84e86a26eebf5b0a96d4de";
        private const string DefaultChannelId      = "ess_block_grid_alerts";
        private const string DefaultChannelName    = "Block Grid Zen Alerts";
        private const string GameDeepLinkScheme    = "blockgrid";

        [MenuItem("Emperor/Push Notifications/1. Generate or Sync ESSNotificationSettings.asset")]
        public static ESSNotificationSettings EnsurePilotSettingsAsset()
        {
            Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "Resources")));
            ESSNotificationSettings asset = AssetDatabase.LoadAssetAtPath<ESSNotificationSettings>(AssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<ESSNotificationSettings>();
                AssetDatabase.CreateAsset(asset, AssetPath);
            }

            asset.GameDisplayName                 = GameDisplayName;
            asset.ExpectedPackageName             = ExpectedPackageName;
            asset.ExpectedFirebaseProjectId       = "ess-multigame-notifications";
            asset.ExpectedFirebaseAppId           = ExpectedFirebaseAppId;
            asset.BackendBaseUrl                  = "https://push-api.emperorsmartsolutions.com";
            asset.RegistrationEndpointPath        = "/api/v1/installations/register";
            asset.RevocationEndpointPath          = "/api/v1/installations/revoke";
            asset.TelemetryEndpointPath           = "/api/v1/events/ingest";
            asset.AllowCleartextHttpInDevBuilds   = false; // Preserves Block Grid Zen usesCleartextTraffic="false"
            asset.EnableNotifications             = true;
            asset.EnableBackendRegistration       = true;
            asset.EnableTelemetryReporting        = true;
            asset.EnableDebugLogging              = false;
            asset.ProviderPreference              = ESSPushProviderPreference.NativeAndroidFidBridge;
            asset.EnablePlayIntegrityAppCheck     = true;
            asset.AllowDebugAppCheckInDevBuilds   = false;
            asset.PermissionPromptMode            = ESSPermissionPromptMode.PromptOnceOnFirstInit;
            asset.DefaultChannelId                = DefaultChannelId;
            asset.DefaultChannelName              = DefaultChannelName;
            asset.DefaultChannelDescription       = $"Daily puzzle alerts, rewards, and updates for {GameDisplayName}.";
            asset.AllowedDeepLinkSchemes          = new[] { "essgame", GameDeepLinkScheme, "https" };
            asset.ReservedNonPushDeepLinkPrefixes = new[] { "carromclash://oauth" };

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ESS Push] Synced {AssetPath} for {GameDisplayName} ({ExpectedPackageName}).");
            return asset;
        }

        [MenuItem("Emperor/Push Notifications/2. Validate Push Setup Or Throw")]
        [MenuItem("Emperor/Block Grid Zen/Validate Push Pilot Setup")]
        public static void ValidatePilotSetupOrThrow()
        {
            ESSNotificationSettings settings = EnsurePilotSettingsAsset();
            BlockGridAndroidBuilder.ValidateAndroidManifestOrThrow();

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string androidPkg = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            ESSValidationReport report = ESSNotificationValidator.ValidateProjectSetup(
                settings,
                projectRoot,
                androidPkg,
                isReleaseBuild: true);

            foreach (ESSValidationIssue issue in report.Issues)
            {
                Debug.Log($"[BlockGridPushPilot] [{issue.Severity}] [{issue.Code}] {issue.Message}");
            }

            if (report.HasErrors)
            {
                string errs = string.Join("; ", report.Issues
                    .Where(i => i.Severity == ESSValidationSeverity.Error)
                    .Select(i => $"{i.Code}: {i.Message}"));
                throw new Exception($"Block Grid Zen push validation failed: {errs}");
            }

            Debug.Log("[BlockGridPushPilot] PASS: Block Grid Zen production push setup & AdMob manifest guards verified cleanly.");
        }

        [MenuItem("Emperor/Block Grid Zen/Build Push Pilot Development APK")]
        public static void BuildPilotDevelopmentApk()
        {
            ValidatePilotSetupOrThrow();

            bool prevUseCustomKeystore = PlayerSettings.Android.useCustomKeystore;
            AndroidArchitecture prevArch = PlayerSettings.Android.targetArchitectures;
            bool prevBuildAab = EditorUserBuildSettings.buildAppBundle;
            bool prevDev = EditorUserBuildSettings.development;

            // Ephemeral build-time-only override for Phase D.2 Development APK (deleted in finally so NEVER left on disk or in Git!)
            string overrideAssetPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Resources", "ess_pilot_dev_override.json"));
            string overrideMetaPath = overrideAssetPath + ".meta";
            bool wroteDevOverride = false;

            try
            {
                string pilotTunnelUrl = Environment.GetEnvironmentVariable("ESS_PILOT_BACKEND_URL");
                string pilotDevToken = Environment.GetEnvironmentVariable("ESS_PILOT_DEV_ATTESTATION");
                if (!string.IsNullOrWhiteSpace(pilotTunnelUrl) && pilotTunnelUrl.Trim().StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    var fields = new System.Collections.Generic.Dictionary<string, object>
                    {
                        ["backendBaseUrl"] = pilotTunnelUrl.Trim(),
                        ["devAttestationToken"] = (pilotDevToken ?? string.Empty).Trim()
                    };
                    File.WriteAllText(overrideAssetPath, ESS.MultiGameNotifications.Utilities.ESSJsonCodec.SerializeObject(fields));
                    wroteDevOverride = true;
                    AssetDatabase.Refresh();
                    Debug.Log($"[BlockGridPushPilot] Injected ephemeral DEV-only HTTPS tunnel config ({pilotTunnelUrl.Trim()}) for Development APK build.");
                }

                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.Android.useCustomKeystore = false; // Debug-signed Dev APK only (restored in finally)
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.development = true;

                string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Android"));
                Directory.CreateDirectory(outDir);
                string outPath = Path.Combine(outDir, "BlockGridZen_PushPilot_Dev.apk");

                var opts = new BuildPlayerOptions
                {
                    scenes = new[] { BlockGridSceneBuilder.ScenePath },
                    locationPathName = outPath,
                    target = BuildTarget.Android,
                    options = BuildOptions.Development
                };

                BuildReport report = BuildPipeline.BuildPlayer(opts);
                if (report.summary.result != BuildResult.Succeeded)
                {
                    throw new Exception(
                        $"Block Grid Zen Push Pilot Dev APK build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
                }

                Debug.Log(
                    $"[BlockGridPushPilot] SUCCESS: Built Development APK at {outPath} ({report.summary.totalSize / (1024f * 1024f):F2} MB)");
            }
            finally
            {
                if (wroteDevOverride)
                {
                    if (File.Exists(overrideAssetPath)) File.Delete(overrideAssetPath);
                    if (File.Exists(overrideMetaPath)) File.Delete(overrideMetaPath);
                    AssetDatabase.Refresh();
                }
                PlayerSettings.Android.useCustomKeystore = prevUseCustomKeystore;
                PlayerSettings.Android.targetArchitectures = prevArch;
                EditorUserBuildSettings.buildAppBundle = prevBuildAab;
                EditorUserBuildSettings.development = prevDev;
                AssetDatabase.SaveAssets();
            }
        }
    }
}
