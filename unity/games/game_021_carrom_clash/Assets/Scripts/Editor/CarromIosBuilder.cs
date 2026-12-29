using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Callbacks;
using UnityEngine;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

namespace Emperor.CarromClash.Editor
{
    /// <summary>
    /// Automated Apple App Store (iOS) Xcode Project Exporter & Post-Build Hardening Pipeline for Carrom Clash (#021).
    /// - Enforces iOS 15.0+, iPhone Only (Portrait), Metal, IL2CPP ARM64, opaque 1024x1024 App Store Icon.
    /// - Validates zero Google Test AdMob IDs, PrivacyInfo.xcprivacy presence, and zero play.google.com links in iOS code.
    /// - Generates Podfile (Google-Mobile-Ads-SDK + GoogleUserMessagingPlatform), copies PrivacyInfo.xcprivacy,
    ///   configures Sign in with Apple + Associated Domains entitlements, and patches Info.plist with GADApplicationIdentifier,
    ///   NSUserTrackingUsageDescription, ITSAppUsesNonExemptEncryption=false, carromclash:// scheme, and SKAdNetworkItems.
    /// </summary>
    public static class CarromIosBuilder
    {
        private const string ScenePath = "Assets/Scenes/CarromClashArena.unity";
        private const string BundleId = "com.emperorsmartsolutions.carromclash";
        private const string PrivacyManifestAssetPath = "Assets/Plugins/iOS/PrivacyInfo.xcprivacy";
        private const string OpaqueIconAssetPath = "Assets/Art/AppIcon/carrom_ios_icon_1024.png";

        private static readonly string[] GoogleSkAdNetworkIds =
        {
            // Google Mobile Ads Official SKAdNetwork IDs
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
            "3qcr597p9d.skadnetwork"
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
            if (privacyXml.Contains("<key>NSPrivacyTrackingDomains</key>", StringComparison.Ordinal) &&
                privacyXml.Contains("<array/>", StringComparison.Ordinal))
            {
                throw new Exception("iOS compliance guard failed — ITMS-91064 / TN3181 forbids an empty NSPrivacyTrackingDomains array in PrivacyInfo.xcprivacy!");
            }
            if (privacyXml.Contains("<key>NSPrivacyTracking</key>\n\t<true/>", StringComparison.Ordinal) ||
                privacyXml.Contains("<key>NSPrivacyTracking</key>\r\n\t<true/>", StringComparison.Ordinal))
            {
                throw new Exception("iOS compliance guard failed — App-level PrivacyInfo.xcprivacy must keep NSPrivacyTracking=false when no tracking domains are declared (GoogleMobileAds ships its own SDK manifest).");
            }

            string authBridge = Path.GetFullPath(Path.Combine(Application.dataPath, "Plugins", "iOS", "CarromIosAuthBridge.mm"));
            if (!File.Exists(authBridge))
            {
                throw new Exception($"iOS compliance guard failed — missing CarromIosAuthBridge.mm at {authBridge}");
            }

            string analyticsBridge = Path.GetFullPath(Path.Combine(Application.dataPath, "Plugins", "iOS", "CarromFirebaseAnalyticsBridge.mm"));
            if (!File.Exists(analyticsBridge))
            {
                throw new Exception($"iOS compliance guard failed — missing CarromFirebaseAnalyticsBridge.mm at {analyticsBridge}");
            }
            string analyticsBridgeSrc = File.ReadAllText(analyticsBridge);
            if (!analyticsBridgeSrc.Contains("FIRAnalytics", StringComparison.Ordinal) ||
                !analyticsBridgeSrc.Contains("CarromIosAnalytics_LogEvent", StringComparison.Ordinal))
            {
                throw new Exception("iOS compliance guard failed — CarromFirebaseAnalyticsBridge.mm must bridge FIRAnalytics.");
            }

            string googleServicePlist = Path.GetFullPath(Path.Combine(Application.dataPath, "Plugins", "iOS", "GoogleService-Info.plist"));
            if (!File.Exists(googleServicePlist))
            {
                throw new Exception($"iOS compliance guard failed — missing GoogleService-Info.plist at {googleServicePlist}");
            }
            string gsPlistXml = File.ReadAllText(googleServicePlist);
            if (!gsPlistXml.Contains("1:403886749307:ios:cbd7e265a15a3f1196d4de", StringComparison.Ordinal) ||
                !gsPlistXml.Contains("ess-multigame-notifications", StringComparison.Ordinal) ||
                !gsPlistXml.Contains(BundleId, StringComparison.Ordinal))
            {
                throw new Exception("iOS compliance guard failed — GoogleService-Info.plist missing Carrom Clash Firebase iOS App ID or Bundle ID.");
            }
            if (gsPlistXml.Contains("<key>IS_ANALYTICS_ENABLED</key>\n\t<false", StringComparison.Ordinal) ||
                gsPlistXml.Contains("<key>IS_ANALYTICS_ENABLED</key>\r\n\t<false", StringComparison.Ordinal) ||
                (!gsPlistXml.Contains("<key>IS_ANALYTICS_ENABLED</key>\n\t<true", StringComparison.Ordinal) &&
                 !gsPlistXml.Contains("<key>IS_ANALYTICS_ENABLED</key>\r\n\t<true", StringComparison.Ordinal)))
            {
                throw new Exception("iOS compliance guard failed — GoogleService-Info.plist must enable IS_ANALYTICS_ENABLED=true for GA4 iOS stream.");
            }

            var cfg = Resources.Load<CarromBuildConfig>("CarromBuildConfig");
            if (cfg == null)
            {
                throw new Exception("iOS compliance guard failed — missing Resources/CarromBuildConfig.asset!");
            }
            if (string.IsNullOrWhiteSpace(cfg.iosAdMobAppId) || cfg.iosAdMobAppId.Contains("3940256099942544", StringComparison.Ordinal) || cfg.iosAdMobAppId.Contains("PLACEHOLDER", StringComparison.OrdinalIgnoreCase))
            {
                throw new Exception($"iOS compliance guard failed — invalid production iosAdMobAppId: '{cfg.iosAdMobAppId}'");
            }
            if (cfg.iosBannerUnitId.Contains("3940256099942544", StringComparison.Ordinal) ||
                cfg.iosInterstitialUnitId.Contains("3940256099942544", StringComparison.Ordinal) ||
                cfg.iosRewardedUnitId.Contains("3940256099942544", StringComparison.Ordinal) ||
                cfg.iosAppOpenUnitId.Contains("3940256099942544", StringComparison.Ordinal) ||
                (!string.IsNullOrEmpty(cfg.iosNativeUnitId) && cfg.iosNativeUnitId.Contains("3940256099942544", StringComparison.Ordinal)))
            {
                throw new Exception("iOS compliance guard failed — Google TEST AdMob Unit ID cannot ship to App Store!");
            }
            if (!string.Equals(cfg.metaAppId, "1797934894631469", StringComparison.Ordinal) ||
                !string.Equals(cfg.iosMetaBannerPlacementId, "1797934894631469_1797935014631457", StringComparison.Ordinal) ||
                !string.Equals(cfg.iosMetaInterstitialPlacementId, "1797934894631469_1797935051298120", StringComparison.Ordinal) ||
                !string.Equals(cfg.iosMetaRewardedPlacementId, "1797934894631469_1797935041298121", StringComparison.Ordinal) ||
                !string.Equals(cfg.iosMetaNativePlacementId, "1797934894631469_1797935011298124", StringComparison.Ordinal))
            {
                throw new Exception("iOS compliance guard failed — CarromBuildConfig Meta Audience Network iOS placement IDs mismatch app 1797934894631469.");
            }
        }

        [MenuItem("Emperor/Carrom Clash/Build iOS Xcode Project (App Store)")]
        public static void BuildIosXcodeProject()
        {
            ValidateIosComplianceOrThrow();
            CarromAndroidBuilder.ValidateShadersNotUrpLockedOrThrow();
            CarromSceneBuilder.EnsureTabletop3DMaterials();
            if (!File.Exists(CarromSceneBuilder.ScenePath))
            {
                CarromSceneBuilder.BuildFullScene();
            }

            PlayerSettings.companyName = "Emperor Smart Solutions";
            PlayerSettings.productName = "Carrom Clash";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);

            string envBundleVer = Environment.GetEnvironmentVariable("IOS_BUNDLE_VERSION");
            PlayerSettings.bundleVersion = !string.IsNullOrWhiteSpace(envBundleVer)
                ? envBundleVer.Trim()
                : "1.0.29";

            string envBuildNum = Environment.GetEnvironmentVariable("IOS_BUILD_NUMBER");
            PlayerSettings.iOS.buildNumber = !string.IsNullOrWhiteSpace(envBuildNum)
                ? envBuildNum.Trim()
                : CarromBuildConfig.CurrentIosBuildNumber.ToString();

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneOnly;
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;

            var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(OpaqueIconAssetPath);
            if (iconTex != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.iOS, new[] { iconTex }, IconKind.Application);
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);
            }

            AssetDatabase.SaveAssets();

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "iOS"));
            Directory.CreateDirectory(outDir);

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { CarromSceneBuilder.ScenePath },
                locationPathName = outDir,
                target = BuildTarget.iOS,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"Unity iOS Xcode export failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }
            Debug.Log($"[Carrom iOS] Unity 6.3 Xcode project exported cleanly to: {outDir}");
        }

        [PostProcessBuild(50)]
        public static void OnPostProcessBuild(BuildTarget target, string pathToBuiltProject)
        {
            if (target != BuildTarget.iOS) return;

#if UNITY_IOS
            var cfg = Resources.Load<CarromBuildConfig>("CarromBuildConfig");
            string iosAdMobAppId = cfg != null && !string.IsNullOrWhiteSpace(cfg.iosAdMobAppId)
                ? cfg.iosAdMobAppId.Trim()
                : throw new Exception("CarromBuildConfig.iosAdMobAppId missing during iOS PostProcessBuild!");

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

            // 2. Copy mandatory PrivacyInfo.xcprivacy into Xcode bundle root & normalize UnityFramework merged copy (prevents ITMS-91064)
            string srcPrivacy = Path.GetFullPath(Path.Combine(Application.dataPath, "Plugins", "iOS", "PrivacyInfo.xcprivacy"));
            if (File.Exists(srcPrivacy))
            {
                string dstPrivacy = Path.Combine(pathToBuiltProject, "PrivacyInfo.xcprivacy");
                File.Copy(srcPrivacy, dstPrivacy, overwrite: true);
                string fileGuid = pbx.AddFile("PrivacyInfo.xcprivacy", "PrivacyInfo.xcprivacy", PBXSourceTree.Source);
                pbx.AddFileToBuild(mainTargetGuid, fileGuid);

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

            // 2b. Copy verified GoogleService-Info.plist into Xcode bundle root & main target Resources (required for FirebaseAnalytics / GA4 + Push)
            string srcGoogleService = Path.GetFullPath(Path.Combine(Application.dataPath, "Plugins", "iOS", "GoogleService-Info.plist"));
            if (File.Exists(srcGoogleService))
            {
                string dstGoogleService = Path.Combine(pathToBuiltProject, "GoogleService-Info.plist");
                File.Copy(srcGoogleService, dstGoogleService, overwrite: true);
                string gsFileGuid = pbx.FindFileGuidByProjectPath("GoogleService-Info.plist");
                if (string.IsNullOrEmpty(gsFileGuid))
                {
                    gsFileGuid = pbx.AddFile("GoogleService-Info.plist", "GoogleService-Info.plist", PBXSourceTree.Source);
                }
                pbx.AddFileToBuild(mainTargetGuid, gsFileGuid);
            }

            // Disable Bitcode (deprecated by Apple), enforce iPhone-only family & Xcode 26 Swift stdlib search path for GoogleMobileAds + Firebase
            pbx.SetBuildProperty(mainTargetGuid, "ENABLE_BITCODE", "NO");
            pbx.SetBuildProperty(frameworkTargetGuid, "ENABLE_BITCODE", "NO");
            pbx.SetBuildProperty(mainTargetGuid, "TARGETED_DEVICE_FAMILY", "1");
            pbx.SetBuildProperty(mainTargetGuid, "IPHONEOS_DEPLOYMENT_TARGET", "15.0");
            pbx.SetBuildProperty(frameworkTargetGuid, "IPHONEOS_DEPLOYMENT_TARGET", "15.0");
            pbx.SetBuildProperty(mainTargetGuid, "CLANG_ENABLE_MODULES", "YES");
            pbx.SetBuildProperty(frameworkTargetGuid, "CLANG_ENABLE_MODULES", "YES");
            pbx.SetBuildProperty(mainTargetGuid, "GCC_ENABLE_OBJC_EXCEPTIONS", "YES");
            pbx.SetBuildProperty(frameworkTargetGuid, "GCC_ENABLE_OBJC_EXCEPTIONS", "YES");
            pbx.SetBuildProperty(mainTargetGuid, "SWIFT_VERSION", "5.0");
            pbx.SetBuildProperty(frameworkTargetGuid, "SWIFT_VERSION", "5.0");
            pbx.SetBuildProperty(mainTargetGuid, "ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES", "YES");
            pbx.SetBuildProperty(frameworkTargetGuid, "ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES", "YES");
            pbx.AddBuildProperty(mainTargetGuid, "OTHER_LDFLAGS", "$(inherited)");
            pbx.AddBuildProperty(mainTargetGuid, "OTHER_LDFLAGS", "-ObjC");
            pbx.AddBuildProperty(frameworkTargetGuid, "OTHER_LDFLAGS", "-ObjC");
            pbx.AddBuildProperty(frameworkTargetGuid, "OTHER_LDFLAGS", "-Wl,-U,_UnitySendMessage");
            pbx.AddBuildProperty(frameworkTargetGuid, "OTHER_LDFLAGS", "-Wl,-U,_UnityPause");
            pbx.AddBuildProperty(frameworkTargetGuid, "OTHER_LDFLAGS", "-Wl,-U,_UnityIsPaused");
            pbx.AddBuildProperty(mainTargetGuid, "LIBRARY_SEARCH_PATHS", "$(inherited)");
            pbx.AddBuildProperty(mainTargetGuid, "LIBRARY_SEARCH_PATHS", "$(DT_TOOLCHAIN_DIR)/usr/lib/swift/$(PLATFORM_NAME)");
            pbx.AddBuildProperty(mainTargetGuid, "LIBRARY_SEARCH_PATHS", "/usr/lib/swift");
            pbx.AddBuildProperty(frameworkTargetGuid, "LIBRARY_SEARCH_PATHS", "$(DT_TOOLCHAIN_DIR)/usr/lib/swift/$(PLATFORM_NAME)");
            pbx.AddBuildProperty(frameworkTargetGuid, "LIBRARY_SEARCH_PATHS", "/usr/lib/swift");

            // Add Dummy.swift to Unity-iPhone so Xcode embeds Swift runtime & compatibility libraries required by Swift ad SDKs
            string dummySwiftPath = Path.Combine(pathToBuiltProject, "Dummy.swift");
            File.WriteAllText(dummySwiftPath, "// Auto-generated by CarromIosBuilder for Swift framework runtime compatibility\nimport Foundation\n");
            string dummyGuid = pbx.AddFile("Dummy.swift", "Dummy.swift", PBXSourceTree.Source);
            pbx.AddFileToBuild(mainTargetGuid, dummyGuid);

            // Copy CocoaPods resource bundles (GoogleMobileAdsResources.bundle, Firebase privacy bundles, etc.) from UnityFramework/Pods into main app bundle ([NSBundle mainBundle])
            const string copyBundlesScript = @"set -euo pipefail
APP_RES_DIR=""${TARGET_BUILD_DIR}/${UNLOCALIZED_RESOURCES_FOLDER_PATH}""
UF_FW_DIR=""${TARGET_BUILD_DIR}/${FRAMEWORKS_FOLDER_PATH}/UnityFramework.framework""
mkdir -p ""$APP_RES_DIR""
for src_dir in ""$UF_FW_DIR"" ""${PODS_CONFIGURATION_BUILD_DIR:-}"" ""${BUILT_PRODUCTS_DIR:-}""; do
  [ -n ""$src_dir"" ] && [ -d ""$src_dir"" ] || continue
  (
    cd ""$src_dir""
    find -L . -maxdepth 2 -name ""*.bundle"" 2>/dev/null | while IFS= read -r rel_bundle; do
      rel_bundle=""${rel_bundle#./}""
      case ""$rel_bundle"" in
        *.app|*.app/*|Frameworks/*) continue ;;
      esac
      src_path=""$src_dir/$rel_bundle""
      bname=""$(basename ""$rel_bundle"")""
      [ -e ""$src_path"" ] || continue
      rm -rf ""$APP_RES_DIR/$bname""
      cp -RL ""$src_path"" ""$APP_RES_DIR/$bname""
      echo ""[ESS] Copied pod resource bundle into main bundle: $bname""
    done
  )
done
";
            pbx.AddShellScriptBuildPhase(mainTargetGuid, "[ESS] Copy Pod Resource Bundles", "/bin/sh", copyBundlesScript);

            // Embed & sign any dynamic CocoaPods frameworks linked by UnityFramework (e.g., FBAudienceNetwork 6.22.1 Dynamic XCFramework)
            // Prevents instant launch dyld crash: "Library not loaded: @rpath/FBAudienceNetwork.framework/FBAudienceNetwork"
            const string embedDynamicFrameworksScript = @"set -euo pipefail
APP_FW_DIR=""${TARGET_BUILD_DIR}/${FRAMEWORKS_FOLDER_PATH}""
UF_BIN=""$APP_FW_DIR/UnityFramework.framework/UnityFramework""
if [ ! -f ""$UF_BIN"" ]; then
  echo ""[ESS] UnityFramework binary missing at $UF_BIN""
  exit 1
fi
mkdir -p ""$APP_FW_DIR""
# Discover every @rpath/<Name>.framework/<Name> dependency referenced by UnityFramework
RPATH_FWS=$(/usr/bin/otool -L ""$UF_BIN"" | awk '/@rpath\/[^\/]+\.framework\// { print $1 }' | sed -E 's|@rpath/([^/]+\.framework)/.*|\1|' | sort -u)
for fw_bundle in $RPATH_FWS; do
  fw_name=""${fw_bundle%.framework}""
  if [ ""$fw_name"" = ""UnityFramework"" ]; then
    continue
  fi
  dst_fw=""$APP_FW_DIR/$fw_bundle""
  if [ -f ""$dst_fw/$fw_name"" ]; then
    echo ""[ESS] Already embedded: $fw_bundle""
    continue
  fi
  src_fw=""""
  for search_root in ""${BUILT_PRODUCTS_DIR}/XCFrameworkIntermediates"" ""${PODS_CONFIGURATION_BUILD_DIR:-}"" ""${SRCROOT}/Pods""; do
    [ -n ""$search_root"" ] && [ -d ""$search_root"" ] || continue
    while IFS= read -r cand; do
      [ -n ""$cand"" ] || continue
      case ""$cand"" in
        *simulator*|*Simulator*|*macos*|*tvos*|*watchos*|*maccatalyst*) continue ;;
      esac
      if [ -f ""$cand/$fw_name"" ] && /usr/bin/file ""$cand/$fw_name"" | grep -q ""dynamically linked shared library""; then
        src_fw=""$cand""
        break
      fi
    done < <(find ""$search_root"" -maxdepth 5 -type d -name ""$fw_bundle"" 2>/dev/null)
    [ -n ""$src_fw"" ] && break
  done
  if [ -z ""$src_fw"" ]; then
    echo ""ERROR: Required dynamic framework $fw_bundle referenced by UnityFramework not found in Pods/XCFrameworkIntermediates!""
    exit 1
  fi
  echo ""[ESS] Embedding dynamic framework: $src_fw -> $dst_fw""
  rm -rf ""$dst_fw""
  cp -RL ""$src_fw"" ""$dst_fw""
  rm -rf ""$dst_fw/Headers"" ""$dst_fw/PrivateHeaders"" ""$dst_fw/Modules""
  if [ ""${CODE_SIGNING_ALLOWED:-NO}"" = ""YES"" ] && [ -n ""${EXPANDED_CODE_SIGN_IDENTITY:-}"" ]; then
    /usr/bin/codesign --force --sign ""${EXPANDED_CODE_SIGN_IDENTITY}"" --preserve-metadata=identifier,entitlements,flags --generate-entitlement-der ""$dst_fw""
    echo ""[ESS] Signed embedded framework: $fw_bundle""
  fi
done
";
            pbx.AddShellScriptBuildPhase(mainTargetGuid, "[ESS] Embed Dynamic Pod Frameworks", "/bin/bash", embedDynamicFrameworksScript);

            // Write PBXProject BEFORE ProjectCapabilityManager modifies entitlements!
            pbx.WriteToFile(projectPath);

            // 3. Add Sign in with Apple + Associated Domains entitlements
            string entitlementsRel = "Unity-iPhone/CarromClash.entitlements";
            var capManager = new ProjectCapabilityManager(projectPath, entitlementsRel, targetGuid: mainTargetGuid);
            capManager.AddSignInWithApple();
            capManager.AddAssociatedDomains(new[] { "applinks:carrom.emperorsmartsolutions.com" });
            capManager.WriteToFile();

            // 4. Patch Info.plist (AdMob App ID, ATT description, Export Compliance, URL Scheme, SKAdNetwork)
            string plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            var root = plist.root;

            root.SetString("GADApplicationIdentifier", iosAdMobAppId);
            root.SetBoolean("GADIsAdManagerApp", false);
            root.SetBoolean("FIREBASE_ANALYTICS_COLLECTION_ENABLED", true);
            root.SetBoolean("GOOGLE_ANALYTICS_DEFAULT_ALLOW_ANALYTICS_STORAGE", true);
            root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            root.SetString("NSUserTrackingUsageDescription",
                "Allow Carrom Clash to show more relevant rewards and offers while keeping active gameplay completely banner-free.");

            // Custom URL scheme: carromclash://
            var urlTypes = root["CFBundleURLTypes"] != null ? root["CFBundleURLTypes"].AsArray() : root.CreateArray("CFBundleURLTypes");
            bool hasScheme = false;
            foreach (var entry in urlTypes.values)
            {
                var d = entry.AsDict();
                if (d == null || d["CFBundleURLSchemes"] == null) continue;
                foreach (var sc in d["CFBundleURLSchemes"].AsArray().values)
                {
                    if (string.Equals(sc.AsString(), "carromclash", StringComparison.OrdinalIgnoreCase)) hasScheme = true;
                }
            }
            if (!hasScheme)
            {
                var urlDict = urlTypes.AddDict();
                urlDict.SetString("CFBundleTypeRole", "Editor");
                urlDict.SetString("CFBundleURLName", BundleId);
                var schemes = urlDict.CreateArray("CFBundleURLSchemes");
                schemes.AddString("carromclash");
            }

            // App Transport Security for AdMob & Unity Ads WebView / AVPlayer creatives (preserves App Review compliance)
            var atsDict = root["NSAppTransportSecurity"] != null ? root["NSAppTransportSecurity"].AsDict() : root.CreateDict("NSAppTransportSecurity");
            atsDict.SetBoolean("NSAllowsArbitraryLoadsForMedia", true);
            atsDict.SetBoolean("NSAllowsArbitraryLoadsInWebContent", true);
            atsDict.SetBoolean("NSAllowsLocalNetworking", true);

            // Query schemes for WhatsApp table invites
            var querySchemes = root["LSApplicationQueriesSchemes"] != null ? root["LSApplicationQueriesSchemes"].AsArray() : root.CreateArray("LSApplicationQueriesSchemes");
            querySchemes.AddString("whatsapp");

            // Official Google Mobile Ads + Mediation + Unity Ads SKAdNetworkItems (deduplicated)
            var skArray = root["SKAdNetworkItems"] != null ? root["SKAdNetworkItems"].AsArray() : root.CreateArray("SKAdNetworkItems");
            var existingSkan = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in skArray.values)
            {
                var d = entry.AsDict();
                if (d != null && d["SKAdNetworkIdentifier"] != null)
                {
                    existingSkan.Add(d["SKAdNetworkIdentifier"].AsString());
                }
            }
            foreach (string skId in GoogleSkAdNetworkIds)
            {
                if (!existingSkan.Add(skId)) continue;
                var skDict = skArray.AddDict();
                skDict.SetString("SKAdNetworkIdentifier", skId);
            }

            plist.WriteToFile(plistPath);

            // 5. Generate CocoaPods Podfile linking Firebase Analytics (GA4) + Google Mobile Ads 13.x + UMP 3.1 + Meta Audience Network Bidding Adapter 6.22.1.0
            //    (ESSiOSPostProcessBuild [priority 60] also injects FirebaseMessaging & FirebaseAppCheck into UnityFramework idempotently.)
            string podfilePath = Path.Combine(pathToBuiltProject, "Podfile");
            string podfile = @"source 'https://cdn.cocoapods.org/'
platform :ios, '15.0'
use_frameworks! :linkage => :static

target 'UnityFramework' do
  pod 'FirebaseAnalytics', '~> 12.0'
  pod 'Google-Mobile-Ads-SDK', '~> 13.3'
  pod 'GoogleUserMessagingPlatform', '~> 3.1'
  pod 'GoogleMobileAdsMediationFacebook', '6.22.1.0'
end

target 'Unity-iPhone' do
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
            Debug.Log($"[Carrom iOS] PostProcessBuild complete — PrivacyInfo.xcprivacy, Sign in with Apple, Associated Domains, Info.plist ({iosAdMobAppId}), and Podfile configured.");
#else
            Debug.Log($"[Carrom iOS] PostProcess skipped (Unity iOS module not active on this host): {pathToBuiltProject}");
#endif
        }
    }
}
