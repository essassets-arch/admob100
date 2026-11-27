using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Callbacks;
using UnityEngine;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

namespace Emperor.NonogramDuel.Editor
{
    /// <summary>
    /// Automated iOS Xcode Post-Build Processor & Headless Xcode Project Builder for InkClash.
    /// - Copies `Assets/Plugins/iOS/brand_notify.caf` (`< 5s` custom brand chime) into the Xcode bundle root.
    /// - Registers Associated Domains (`applinks:play.inkclash.app`) for 1-tap `INK-XXXX` Universal Links.
    /// - Registers `inkclash://` custom URL scheme & `remote-notification` background mode in `Info.plist`.
    /// </summary>
    public static class InkClashIosPostProcess
    {
        private const string ScenePath = "Assets/Scenes/NonogramDuelStudio.unity";
        private const string BrandCafAssetPath = "Assets/Plugins/iOS/brand_notify.caf";

        [MenuItem("Emperor/Build iOS Xcode Project (TestFlight)")]
        public static void BuildIosXcodeProject()
        {
            if (!File.Exists(ScenePath))
            {
                NonogramStudioSceneBuilder.BuildFullGameScene();
            }

            PlayerSettings.companyName = "Emperor Smart Solutions";
            PlayerSettings.productName = "InkClash";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, "com.emperorsmartsolutions.nonogramduelstudio");
            PlayerSettings.bundleVersion = "2.1.0";
            PlayerSettings.iOS.buildNumber = "3";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "iOS"));
            Directory.CreateDirectory(outDir);

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outDir,
                target = BuildTarget.iOS,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"Unity iOS Xcode export failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }
            Debug.Log($"[Emperor #001] Unity 6.3 iOS Xcode project exported cleanly at: {outDir}");
        }

        [PostProcessBuild(50)]
        public static void OnPostProcessBuild(BuildTarget target, string pathToBuiltProject)
        {
            if (target != BuildTarget.iOS) return;

#if UNITY_IOS
            string projectPath = PBXProject.GetPBXProjectPath(pathToBuiltProject);
            var pbx = new PBXProject();
            pbx.ReadFromFile(projectPath);

            string mainTargetGuid = pbx.GetUnityMainTargetGuid();

            // 1. Copy mastered brand_notify.caf (< 5s) directly into Xcode bundle root for UNNotificationSound
            string srcCaf = Path.GetFullPath(BrandCafAssetPath);
            if (File.Exists(srcCaf))
            {
                string dstCaf = Path.Combine(pathToBuiltProject, "brand_notify.caf");
                File.Copy(srcCaf, dstCaf, overwrite: true);
                string fileGuid = pbx.AddFile("brand_notify.caf", "brand_notify.caf", PBXSourceTree.Source);
                pbx.AddFileToBuild(mainTargetGuid, fileGuid);
                Debug.Log("[InkClash iOS] Bundled custom notification sound brand_notify.caf into Xcode main target.");
            }
            else
            {
                Debug.LogWarning($"[InkClash iOS] Missing {BrandCafAssetPath}; custom push sound not copied.");
            }

            // Persist brand_notify.caf PBX changes BEFORE ProjectCapabilityManager reads & updates project.pbxproj,
            // otherwise a subsequent pbx.WriteToFile() would overwrite CODE_SIGN_ENTITLEMENTS & capabilities!
            pbx.WriteToFile(projectPath);

            // 2. Configure Associated Domains entitlement (`applinks:play.inkclash.app`), Push & Sign in with Apple
            string entitlementsRel = "Unity-iPhone/InkClash.entitlements";
            var capManager = new ProjectCapabilityManager(projectPath, entitlementsRel, targetGuid: mainTargetGuid);
            capManager.AddAssociatedDomains(new[] { "applinks:play.inkclash.app" });
            capManager.AddPushNotifications(development: false);
            capManager.AddSignInWithApple();
            capManager.WriteToFile();

            // 3. Configure Info.plist URL scheme (`inkclash://`), remote-notification background mode, and SKAdNetwork
            string plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            var root = plist.root;

            var bgModes = root["UIBackgroundModes"] != null ? root["UIBackgroundModes"].AsArray() : root.CreateArray("UIBackgroundModes");
            bool hasRemote = false;
            foreach (var elem in bgModes.values)
            {
                if (elem.AsString() == "remote-notification") hasRemote = true;
            }
            if (!hasRemote) bgModes.AddString("remote-notification");

            var urlTypes = root["CFBundleURLTypes"] != null ? root["CFBundleURLTypes"].AsArray() : root.CreateArray("CFBundleURLTypes");
            bool hasInkClashScheme = false;
            foreach (var entry in urlTypes.values)
            {
                var dict = entry.AsDict();
                if (dict == null || dict["CFBundleURLSchemes"] == null) continue;
                foreach (var sc in dict["CFBundleURLSchemes"].AsArray().values)
                {
                    if (string.Equals(sc.AsString(), "inkclash", StringComparison.OrdinalIgnoreCase)) hasInkClashScheme = true;
                }
            }
            if (!hasInkClashScheme)
            {
                var urlDict = urlTypes.AddDict();
                urlDict.SetString("CFBundleTypeRole", "Editor");
                urlDict.SetString("CFBundleURLName", "com.emperorsmartsolutions.inkclash");
                var schemes = urlDict.CreateArray("CFBundleURLSchemes");
                schemes.AddString("inkclash");
            }

            plist.WriteToFile(plistPath);
            Debug.Log("[InkClash iOS] Configured Associated Domains (applinks:play.inkclash.app), inkclash:// scheme, and brand_notify.caf.");
#else
            Debug.Log($"[InkClash iOS] PostProcess skipped (Unity iOS module not active on this host): {pathToBuiltProject}");
#endif
        }
    }
}
