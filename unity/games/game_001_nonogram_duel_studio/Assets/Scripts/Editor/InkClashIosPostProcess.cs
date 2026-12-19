using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Callbacks;
using UnityEngine;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

namespace Emperor.NonogramDuel.Editor
{
    /// <summary>
    /// Automated Apple App Store (iOS) Xcode Project Exporter & Post-Build Hardening Pipeline for InkClash (#001).
    /// - Enforces iOS 15.0+, iPhone Only (Portrait), IL2CPP ARM64, opaque 1024x1024 RGB App Store Icon.
    /// - Validates TN3181 PrivacyInfo.xcprivacy (preventing ITMS-91064), InkClashIosAuthBridge.mm, production iOS AdMob IDs,
    ///   and Unity Ads iOS fallback/mediation IDs.
    /// - Generates Podfile (Google-Mobile-Ads-SDK + GoogleUserMessagingPlatform + UnityAds + GoogleMobileAdsMediationUnity),
    ///   bundles brand_notify.caf + PrivacyInfo.xcprivacy, enables Sign in with Apple / Push Notifications / Associated Domains,
    ///   and patches Info.plist with GADApplicationIdentifier, ATT prompt, ITSAppUsesNonExemptEncryption=false, and SKAdNetworkItems.
    /// </summary>
    public static class InkClashIosPostProcess
    {
        private const string ScenePath = "Assets/Scenes/NonogramDuelStudio.unity";
        private const string BundleId = "com.emperorsmartsolutions.nonogramduelstudio";
        private const string BrandCafAssetPath = "Assets/Plugins/iOS/brand_notify.caf";
        private const string PrivacyManifestAssetPath = "Assets/Plugins/iOS/PrivacyInfo.xcprivacy";
        private const string OpaqueIconAssetPath = "Assets/Art/AppIcon/inkclash_ios_icon_1024.png";

        private static readonly string[] GoogleAndUnitySkAdNetworkIds =
        {
            "cstr6suwn9.skadnetwork", "4fzdc2evr5.skadnetwork", "2fnua5tdw4.skadnetwork",
            "ydx93a7ass.skadnetwork", "p78axxw29g.skadnetwork", "v72qych5uu.skadnetwork",
            "ludvb6z3bs.skadnetwork", "cp8zw746q7.skadnetwork", "3sh42y64q3.skadnetwork",
            "c6k4g5qg8m.skadnetwork", "s39g8k73mm.skadnetwork", "3qy4746246.skadnetwork",
            "f38h382jlk.skadnetwork", "hs6bdukanm.skadnetwork", "mlmmfzh3r3.skadnetwork",
            "v4nxqhlyqp.skadnetwork", "wzmmz9fp6w.skadnetwork", "su67r6k2v3.skadnetwork",
            "yclnxrl5pm.skadnetwork", "t38b2kh725.skadnetwork", "7ug5zh24hu.skadnetwork",
            "gta9lk7p23.skadnetwork", "vutu7akeur.skadnetwork", "y5ghdn5j9k.skadnetwork",
            "v9wttpbfk9.skadnetwork", "n38lu8286q.skadnetwork", "47vhws6wlr.skadnetwork",
            "kbd757ywx3.skadnetwork", "9t245vhmpl.skadnetwork", "a2p9lx4jpn.skadnetwork",
            "22mmun2rn5.skadnetwork", "44jx6755aq.skadnetwork", "k674qkevps.skadnetwork",
            "4468km3ulz.skadnetwork", "2u9pt9hc89.skadnetwork", "8s468mfl3y.skadnetwork",
            "klf5c3l5u5.skadnetwork", "ppxm28t8ap.skadnetwork", "kbmxgpxpgc.skadnetwork",
            "uw77j35x4d.skadnetwork", "578prtvx9j.skadnetwork", "4dzt52r2t5.skadnetwork",
            "tl55sbb4fm.skadnetwork", "c3frkrj4fj.skadnetwork", "e5fvkxwrpn.skadnetwork",
            "8c4e2ghe7u.skadnetwork", "3rd42ekr43.skadnetwork", "97r2b46745.skadnetwork",
            "3qcr597p9d.skadnetwork",
            // Unity Ads Primary SKAdNetwork ID
            "4468km3qt4.skadnetwork"
        };

        public static void ValidateIosComplianceOrThrow()
        {
            string privacyFull = Path.GetFullPath(Path.Combine(Application.dataPath, "Plugins", "iOS", "PrivacyInfo.xcprivacy"));
            if (!File.Exists(privacyFull))
            {
                throw new Exception($"iOS compliance guard failed — missing mandatory PrivacyInfo.xcprivacy at {privacyFull}");
            }
            string privacyXml = File.ReadAllText(privacyFull);
            if (!privacyXml.Contains("NSPrivacyAccessedAPICategoryUserDefaults", StringComparison.Ordinal))
            {
                throw new Exception("iOS compliance guard failed — PrivacyInfo.xcprivacy missing NSPrivacyAccessedAPICategoryUserDefaults (CA92.1)!");
            }
            if (privacyXml.Contains("<key>NSPrivacyTrackingDomains</key>", StringComparison.Ordinal))
            {
                throw new Exception("iOS compliance guard failed — ITMS-91064 / TN3181 requires omitting NSPrivacyTrackingDomains when NSPrivacyTracking=false!");
            }
            if (privacyXml.Contains("<key>NSPrivacyTracking</key>\n\t<true/>", StringComparison.Ordinal) ||
                privacyXml.Contains("<key>NSPrivacyTracking</key>\r\n\t<true/>", StringComparison.Ordinal))
            {
                throw new Exception("iOS compliance guard failed — App-level PrivacyInfo.xcprivacy must keep NSPrivacyTracking=false.");
            }

            string authBridge = Path.GetFullPath(Path.Combine(Application.dataPath, "Plugins", "iOS", "InkClashIosAuthBridge.mm"));
            if (!File.Exists(authBridge))
            {
                throw new Exception($"iOS compliance guard failed — missing InkClashIosAuthBridge.mm at {authBridge}");
            }

            string iconFull = Path.GetFullPath(Path.Combine(Application.dataPath, "Art", "AppIcon", "inkclash_ios_icon_1024.png"));
            if (!File.Exists(iconFull))
            {
                throw new Exception($"iOS compliance guard failed — missing opaque 1024x1024 iOS icon at {iconFull}");
            }
            byte[] png = File.ReadAllBytes(iconFull);
            if (png.Length < 26 || png[25] != 2)
            {
                throw new Exception($"iOS compliance guard failed — inkclash_ios_icon_1024.png must be opaque 24-bit RGB (PNG ColorType=2), observed ColorType={(png.Length >= 26 ? png[25] : -1)}!");
            }

            if (string.IsNullOrWhiteSpace(InkClashBuildConfig.IosAdMobAppId) ||
                InkClashBuildConfig.IosAdMobAppId.Contains("3940256099942544", StringComparison.Ordinal) ||
                InkClashBuildConfig.IosBannerUnitId.Contains("3940256099942544", StringComparison.Ordinal) ||
                InkClashBuildConfig.IosInterstitialUnitId.Contains("3940256099942544", StringComparison.Ordinal) ||
                InkClashBuildConfig.IosRewardedUnitId.Contains("3940256099942544", StringComparison.Ordinal) ||
                InkClashBuildConfig.IosAppOpenUnitId.Contains("3940256099942544", StringComparison.Ordinal))
            {
                throw new Exception("iOS compliance guard failed — Google TEST AdMob ID cannot ship to Apple App Store!");
            }

            if (string.IsNullOrWhiteSpace(InkClashBuildConfig.IosUnityAdsGameId) ||
                string.IsNullOrWhiteSpace(InkClashBuildConfig.IosUnityAdsBannerPlacement) ||
                string.IsNullOrWhiteSpace(InkClashBuildConfig.IosUnityAdsInterstitialPlacement) ||
                string.IsNullOrWhiteSpace(InkClashBuildConfig.IosUnityAdsRewardedPlacement))
            {
                throw new Exception("iOS compliance guard failed — Unity Ads iOS Game ID or placements are empty!");
            }
        }

        [MenuItem("Emperor/Build iOS Xcode Project (App Store)")]
        public static void BuildIosXcodeProject()
        {
            ValidateIosComplianceOrThrow();
            NonogramAndroidBuilder.ValidateShadersNotUrpLockedOrThrow();

            if (!File.Exists(ScenePath))
            {
                NonogramStudioSceneBuilder.BuildFullGameScene();
            }

            string prevBundleVer = PlayerSettings.bundleVersion;
            PlayerSettings.companyName = "Emperor Smart Solutions";
            PlayerSettings.productName = "InkClash";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);

            string envBundleVer = Environment.GetEnvironmentVariable("IOS_BUNDLE_VERSION");
            PlayerSettings.bundleVersion = !string.IsNullOrWhiteSpace(envBundleVer)
                ? envBundleVer.Trim()
                : InkClashBuildConfig.IosVersionName;

            string envBuildNum = Environment.GetEnvironmentVariable("IOS_BUILD_NUMBER");
            PlayerSettings.iOS.buildNumber = !string.IsNullOrWhiteSpace(envBuildNum)
                ? envBuildNum.Trim()
                : InkClashBuildConfig.CurrentIosBuildNumber.ToString();

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneOnly;
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;

            AssetDatabase.Refresh();
            var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(OpaqueIconAssetPath);
            if (iconTex != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.iOS, new[] { iconTex }, IconKind.Application);
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);
            }

            AssetDatabase.SaveAssets();

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "iOS"));
            if (Directory.Exists(outDir))
            {
                Directory.Delete(outDir, recursive: true);
            }
            Directory.CreateDirectory(outDir);

            try
            {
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
                Debug.Log($"[InkClash iOS] Unity 6.3 Xcode project exported cleanly at: {outDir}");
            }
            finally
            {
                // Restore shared bundleVersion so Android ProjectSettings.asset version stays intact
                PlayerSettings.bundleVersion = prevBundleVer;
                AssetDatabase.SaveAssets();
            }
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
            string frameworkTargetGuid = pbx.GetUnityFrameworkTargetGuid();

            // 1. Add required Apple system frameworks
            string[] frameworks =
            {
                "AppTrackingTransparency.framework",
                "AdSupport.framework",
                "AuthenticationServices.framework",
                "StoreKit.framework",
                "WebKit.framework"
            };
            foreach (string fw in frameworks)
            {
                pbx.AddFrameworkToProject(frameworkTargetGuid, fw, false);
                pbx.AddFrameworkToProject(mainTargetGuid, fw, false);
            }

            // 2. Copy mastered brand_notify.caf (< 5s) into Xcode bundle root for UNNotificationSound
            string srcCaf = Path.GetFullPath(BrandCafAssetPath);
            if (File.Exists(srcCaf))
            {
                string dstCaf = Path.Combine(pathToBuiltProject, "brand_notify.caf");
                File.Copy(srcCaf, dstCaf, overwrite: true);
                string fileGuid = pbx.AddFile("brand_notify.caf", "brand_notify.caf", PBXSourceTree.Source);
                pbx.AddFileToBuild(mainTargetGuid, fileGuid);
                Debug.Log("[InkClash iOS] Bundled custom notification sound brand_notify.caf into Xcode main target.");
            }

            // 3. Copy TN3181 PrivacyInfo.xcprivacy into Xcode bundle root & normalize UnityFramework copy (prevents ITMS-91064)
            string srcPrivacy = Path.GetFullPath(PrivacyManifestAssetPath);
            if (File.Exists(srcPrivacy))
            {
                string dstPrivacy = Path.Combine(pathToBuiltProject, "PrivacyInfo.xcprivacy");
                File.Copy(srcPrivacy, dstPrivacy, overwrite: true);
                string privGuid = pbx.AddFile("PrivacyInfo.xcprivacy", "PrivacyInfo.xcprivacy", PBXSourceTree.Source);
                pbx.AddFileToBuild(mainTargetGuid, privGuid);

                string ufPrivacy = Path.Combine(pathToBuiltProject, "UnityFramework", "PrivacyInfo.xcprivacy");
                if (File.Exists(ufPrivacy))
                {
                    var ufPlist = new PlistDocument();
                    ufPlist.ReadFromFile(ufPrivacy);
                    ufPlist.root.SetBoolean("NSPrivacyTracking", false);
                    ufPlist.root.values.Remove("NSPrivacyTrackingDomains");
                    ufPlist.WriteToFile(ufPrivacy);
                }
            }

            // Disable Bitcode, enforce iPhone-only family & Xcode 26 Swift stdlib search paths for GoogleMobileAds
            pbx.SetBuildProperty(mainTargetGuid, "ENABLE_BITCODE", "NO");
            pbx.SetBuildProperty(frameworkTargetGuid, "ENABLE_BITCODE", "NO");
            pbx.SetBuildProperty(mainTargetGuid, "TARGETED_DEVICE_FAMILY", "1");
            pbx.SetBuildProperty(mainTargetGuid, "IPHONEOS_DEPLOYMENT_TARGET", "15.0");
            pbx.SetBuildProperty(frameworkTargetGuid, "IPHONEOS_DEPLOYMENT_TARGET", "15.0");
            pbx.SetBuildProperty(mainTargetGuid, "SWIFT_VERSION", "5.0");
            pbx.SetBuildProperty(frameworkTargetGuid, "SWIFT_VERSION", "5.0");
            pbx.SetBuildProperty(mainTargetGuid, "ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES", "YES");
            pbx.SetBuildProperty(frameworkTargetGuid, "ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES", "YES");
            pbx.AddBuildProperty(frameworkTargetGuid, "LIBRARY_SEARCH_PATHS", "$(DT_TOOLCHAIN_DIR)/usr/lib/swift/$(PLATFORM_NAME)");
            pbx.AddBuildProperty(frameworkTargetGuid, "LIBRARY_SEARCH_PATHS", "/usr/lib/swift");

            // Persist PBX changes BEFORE ProjectCapabilityManager modifies project.pbxproj & entitlements!
            pbx.WriteToFile(projectPath);

            // 4. Configure Associated Domains, Push Notifications & Sign in with Apple capabilities
            string entitlementsRel = "Unity-iPhone/InkClash.entitlements";
            var capManager = new ProjectCapabilityManager(projectPath, entitlementsRel, targetGuid: mainTargetGuid);
            capManager.AddAssociatedDomains(new[] { "applinks:nonogram.emperorsmartsolutions.com" });
            capManager.AddPushNotifications(development: false);
            capManager.AddSignInWithApple();
            capManager.WriteToFile();

            // 5. Patch Info.plist (AdMob App ID, ATT prompt, Export Compliance, URL Scheme, Background Mode, SKAdNetwork)
            string plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            var root = plist.root;

            root.SetString("GADApplicationIdentifier", InkClashBuildConfig.IosAdMobAppId);
            root.SetBoolean("GADIsAdManagerApp", false);
            root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            root.SetString("NSUserTrackingUsageDescription",
                "Allow InkClash to show more relevant rewards and offers while keeping active puzzles completely banner-free.");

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
                urlDict.SetString("CFBundleURLName", BundleId);
                var schemes = urlDict.CreateArray("CFBundleURLSchemes");
                schemes.AddString("inkclash");
            }

            var querySchemes = root["LSApplicationQueriesSchemes"] != null ? root["LSApplicationQueriesSchemes"].AsArray() : root.CreateArray("LSApplicationQueriesSchemes");
            querySchemes.AddString("whatsapp");

            var skArray = root["SKAdNetworkItems"] != null ? root["SKAdNetworkItems"].AsArray() : root.CreateArray("SKAdNetworkItems");
            var existingSkan = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in skArray.values)
            {
                var d = entry.AsDict();
                if (d != null && d["SKAdNetworkIdentifier"] != null)
                {
                    existingSkan.Add(d["SKAdNetworkIdentifier"].AsString());
                }
            }
            foreach (string skId in GoogleAndUnitySkAdNetworkIds)
            {
                if (!existingSkan.Add(skId)) continue;
                var skDict = skArray.AddDict();
                skDict.SetString("SKAdNetworkIdentifier", skId);
            }

            plist.WriteToFile(plistPath);

            // 6. Generate CocoaPods Podfile linking Google Mobile Ads + UMP + Unity Ads 4.22.0 + Unity Mediation Adapter 4.22.0.0
            string podfilePath = Path.Combine(pathToBuiltProject, "Podfile");
            string podfile = @"source 'https://cdn.cocoapods.org/'
platform :ios, '15.0'

target 'UnityFramework' do
  use_frameworks! :linkage => :static
  pod 'Google-Mobile-Ads-SDK', '~> 13.3'
  pod 'GoogleUserMessagingPlatform', '~> 2.7'
  pod 'UnityAds', '4.22.0'
  pod 'GoogleMobileAdsMediationUnity', '4.22.0.0'
end

post_install do |installer|
  installer.pods_project.targets.each do |target|
    target.build_configurations.each do |config|
      config.build_settings['IPHONEOS_DEPLOYMENT_TARGET'] = '15.0'
      config.build_settings['ENABLE_BITCODE'] = 'NO'
      if target.respond_to?(:product_type) && target.product_type == 'com.apple.product-type.bundle'
        config.build_settings['CODE_SIGNING_ALLOWED'] = 'NO'
      end
    end
  end
end
";
            File.WriteAllText(podfilePath, podfile);
            Debug.Log($"[InkClash iOS] PostProcessBuild complete — PrivacyInfo.xcprivacy, Sign in with Apple, Associated Domains, Info.plist ({InkClashBuildConfig.IosAdMobAppId}), brand_notify.caf, and Podfile configured.");
#else
            Debug.Log($"[InkClash iOS] PostProcess skipped (Unity iOS module not active on this host): {pathToBuiltProject}");
#endif
        }
    }
}
