using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Emperor.CarromClash.Editor;
using ESS.MultiGameNotifications.Core;
using ESS.MultiGameNotifications.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Emperor.CarromClash.Push.Editor
{
    public static class ESSGamePushEditorHelper
    {
        private const string AssetPath                = "Assets/Resources/ESSNotificationSettings.asset";
        private const string GameDisplayName          = "Carrom Clash";
        private const string ExpectedPackageName      = "com.emperorsmartsolutions.carromclash";
        private const string ExpectedFirebaseAppId    = "1:403886749307:android:ee1e52da3229272296d4de";
        private const string ExpectedIosFirebaseAppId = "1:403886749307:ios:cbd7e265a15a3f1196d4de";
        private const string AppleTeamId              = "TK76923XQR";
        private const string DefaultChannelId         = "ess_carrom_alerts";
        private const string DefaultChannelName       = "Carrom Clash Alerts";
        private const string GameDeepLinkScheme       = "carromclash";

        [MenuItem("Emperor/Push Notifications/1. Generate or Sync ESSNotificationSettings.asset")]
        public static ESSNotificationSettings EnsureSettingsAsset()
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
            asset.ExpectedIosBundleId             = ExpectedPackageName;
            asset.ExpectedIosFirebaseAppId        = ExpectedIosFirebaseAppId;
            asset.AppleTeamId                     = AppleTeamId;
            asset.EnableAppleAppCheck             = true;
            asset.AutoGenerateIosPodfile          = true;
            asset.BackendBaseUrl                  = "https://push-api.emperorsmartsolutions.com";
            asset.RegistrationEndpointPath        = "/api/v1/installations/register";
            asset.RevocationEndpointPath          = "/api/v1/installations/revoke";
            asset.TelemetryEndpointPath           = "/api/v1/events/ingest";
            asset.AllowCleartextHttpInDevBuilds   = false;
            asset.EnableNotifications             = true;
            asset.EnableBackendRegistration       = true;
            asset.EnableTelemetryReporting        = true;
            asset.EnableDebugLogging              = false;
            asset.ProviderPreference              = ESSPushProviderPreference.AutoDetect;
            asset.EnablePlayIntegrityAppCheck     = true;
            asset.AllowDebugAppCheckInDevBuilds   = false;
            asset.PermissionPromptMode            = ESSPermissionPromptMode.PromptOnceOnFirstInit;
            asset.DefaultChannelId                = DefaultChannelId;
            asset.DefaultChannelName              = DefaultChannelName;
            asset.DefaultChannelDescription       = $"Match alerts, daily rewards, and club updates for {GameDisplayName}.";
            asset.AllowedDeepLinkSchemes          = new[] { "essgame", GameDeepLinkScheme, "https" };
            asset.AutoOpenHttpsClickUrls          = true;
            asset.ReservedNonPushDeepLinkPrefixes = new[] { "carromclash://oauth" };

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ESS Push] Synced {AssetPath} for {GameDisplayName} ({ExpectedPackageName}).");
            return asset;
        }

        [MenuItem("Emperor/Push Notifications/2. Validate Push Setup Or Throw")]
        public static void ValidatePushSetupOrThrow()
        {
            ESSNotificationSettings settings = EnsureSettingsAsset();
            CarromAndroidBuilder.ValidateAndroidManifestOrThrow();
            CarromAndroidBuilder.ValidateFirebaseConfigOrThrow();

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string androidPkg = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            ESSValidationReport report = ESSNotificationValidator.ValidateProjectSetup(
                settings,
                projectRoot,
                androidPkg,
                isReleaseBuild: true);

            foreach (ESSValidationIssue issue in report.Issues)
            {
                Debug.Log($"[ESS Push] [{issue.Severity}] [{issue.Code}] {issue.Message}");
            }

            List<ESSValidationIssue> errors = report.Issues.Where(i => i.Severity == ESSValidationSeverity.Error).ToList();
            if (errors.Count > 0)
            {
                throw new Exception("ESS Push validation failed:\n- " +
                    string.Join("\n- ", errors.Select(e => $"{e.Code}: {e.Message}")));
            }

            Debug.Log($"[ESS Push] PASS: {GameDisplayName} push integration validated cleanly.");
        }
    }
}
