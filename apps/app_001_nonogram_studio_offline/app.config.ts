import type { ExpoConfig } from "expo/config";

const IS_PROD = process.env.APP_ENV === "production";

const config: ExpoConfig = {
  name: "Nonogram Studio Offline",
  slug: "nonogram-studio-offline",
  version: "1.0.0",
  orientation: "portrait",
  icon: "./assets/icon.png",
  userInterfaceStyle: "light",
  splash: {
    image: "./assets/icon.png",
    resizeMode: "contain",
    backgroundColor: "#F5F5F2"
  },
  ios: {
    bundleIdentifier: "com.emperorsmartsolutions.nonogram-studio-offline",
    supportsTablet: true,
    infoPlist: {
      NSUserTrackingUsageDescription:
        "Allow tracking to deliver more relevant ads and keep Nonogram Studio Offline 100% free.",
      ITSAppUsesNonExemptEncryption: false
    }
  },
  android: {
    package: "com.emperorsmartsolutions.nonogram_studio_offline",
    versionCode: 1,
    allowBackup: true,
    edgeToEdgeEnabled: true,
    adaptiveIcon: {
      foregroundImage: "./assets/adaptive-icon.png",
      backgroundColor: "#1E293B"
    }
  },
  web: {
    bundler: "metro",
    output: "single"
  },
  plugins: [
    ["./plugins/withShortCxxDir", { appId: "001" }],
    [
      "../../tools/expo-plugins/withReleaseSigning",
      { appSlug: "nonogram-studio-offline", keystoreAlias: "emperor_001_nonogram_studio_offline" }
    ],
    "expo-font",
    "expo-sqlite",
    "expo-notifications",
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
          "Allow tracking to keep Nonogram Studio Offline free with relevant ads."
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
    appId: "001",
    studio: "Emperor Smart Solutions",
    privacyPolicyUrl: "https://emperorsmartsolutions.com/privacy/nonogram-studio-offline/",
    crossPromoFeedUrl: "https://emperorsmartsolutions.com/portfolio/feed.json"
  }
};

export default config;
