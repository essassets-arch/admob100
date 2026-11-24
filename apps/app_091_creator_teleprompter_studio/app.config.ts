import type { ExpoConfig } from "expo/config";

const IS_PROD = process.env.APP_ENV === "production";

const config: ExpoConfig = {
  name: "Creator Teleprompter Studio",
  slug: "creator-teleprompter-studio",
  version: "1.0.0",
  orientation: "default",
  icon: "./assets/icon.png",
  userInterfaceStyle: "light",
  splash: {
    image: "./assets/icon.png",
    resizeMode: "contain",
    backgroundColor: "#F5F5F2"
  },
  ios: {
    bundleIdentifier: "com.emperorsmartsolutions.creator-teleprompter-studio",
    supportsTablet: true,
    infoPlist: {
      NSCameraUsageDescription:
        "Use the front camera strictly as an optional framing preview behind your teleprompter script. Zero footage is uploaded.",
      NSUserTrackingUsageDescription:
        "Allow tracking to deliver more relevant ads and keep Creator Teleprompter Studio 100% free.",
      ITSAppUsesNonExemptEncryption: false
    }
  },
  android: {
    package: "com.emperorsmartsolutions.creator_teleprompter_studio",
    versionCode: 1,
    allowBackup: true,
    edgeToEdgeEnabled: true,
    adaptiveIcon: {
      foregroundImage: "./assets/adaptive-icon.png",
      backgroundColor: "#0F172A"
    }
  },
  web: {
    bundler: "metro",
    output: "single"
  },
  plugins: [
    ["./plugins/withShortCxxDir", { appId: "091" }],
    [
      "../../tools/expo-plugins/withReleaseSigning",
      { appSlug: "creator-teleprompter-studio", keystoreAlias: "emperor_091_creator_teleprompter_studio" }
    ],
    "expo-font",
    "expo-sqlite",
    "expo-notifications",
    [
      "expo-camera",
      {
        cameraPermission:
          "Allow Creator Teleprompter Studio to display an optional front-camera framing preview behind your script.",
        recordAudioAndroid: false
      }
    ],
    [
      "expo-build-properties",
      {
        android: {
          compileSdkVersion: 36,
          targetSdkVersion: 36,
          buildToolsVersion: "36.0.0"
        }
      }
    ],
    [
      "expo-tracking-transparency",
      {
        userTrackingPermission:
          "Allow tracking to keep Creator Teleprompter Studio free with relevant ads."
      }
    ],
    [
      "react-native-google-mobile-ads",
      {
        androidAppId: IS_PROD
          ? "ca-app-pub-PLACEHOLDER~ANDROID_APP_ID"
          : "ca-app-pub-3940256099942544~3347511713",
        iosAppId: IS_PROD
          ? "ca-app-pub-PLACEHOLDER~IOS_APP_ID"
          : "ca-app-pub-3940256099942544~1458002511",
        delayAppMeasurementInit: true
      }
    ]
  ],
  extra: {
    appId: "091",
    studio: "Emperor Smart Solutions",
    privacyPolicyUrl: "https://emperorsmartsolutions.com/privacy/creator-teleprompter-studio/",
    crossPromoFeedUrl: "https://emperorsmartsolutions.com/portfolio/feed.json"
  }
};

export default config;
