import fs from "node:fs";
import path from "node:path";
import { loadAllManifests, loadPortfolioConfig, REPO_ROOT } from "./catalog-data.js";

const cliArgs = process.argv.slice(2).filter((a) => a !== "--");
const target = cliArgs[0];
if (!target) {
  console.error("Usage: pnpm run scaffold:app <id|slug>  (e.g., pnpm run scaffold:app 001)");
  process.exit(1);
}

const cfg = loadPortfolioConfig();
const apps = loadAllManifests();
const padded = /^\d+$/.test(target) ? target.padStart(3, "0") : target;
const app = apps.find((a) => a.id === padded || a.slug === target);

if (!app) {
  console.error(`[scaffold] App "${target}" not found in registry.`);
  process.exit(1);
}

const pkgSlug = app.slug.replace(/-/g, "_");
const appDir = path.join(REPO_ROOT, "apps", `app_${app.id}_${pkgSlug}`);
if (fs.existsSync(appDir)) {
  console.error(`[scaffold] Directory already exists: ${appDir}`);
  process.exit(1);
}

fs.mkdirSync(path.join(appDir, "src", "screens"), { recursive: true });
fs.mkdirSync(path.join(appDir, "assets"), { recursive: true });
fs.mkdirSync(path.join(appDir, "plugins"), { recursive: true });

// Copy rendered 1024x1024 PNG logo straight into the Expo app assets!
const srcIcon = path.join(REPO_ROOT, app.assets.iconPngPath);
if (fs.existsSync(srcIcon)) {
  fs.copyFileSync(srcIcon, path.join(appDir, "assets", "icon.png"));
  fs.copyFileSync(srcIcon, path.join(appDir, "assets", "adaptive-icon.png"));
}

// 1. package.json
const pkgJson = {
  name: `@emperor/app-${app.id}-${app.slug}`,
  version: app.release.versionName,
  private: true,
  main: "index.ts",
  scripts: {
    start: "expo start --dev-client",
    "prebuild:android": "expo prebuild --platform android",
    "android:local": "expo run:android",
    "android:apk": "expo prebuild --platform android --no-install && cd android && ./gradlew assembleRelease -PreactNativeArchitectures=arm64-v8a,armeabi-v7a --no-daemon",
    "android:aab": "expo prebuild --platform android --no-install && cd android && ./gradlew bundleRelease --no-daemon",
    "web:export": "expo export --platform web",
    "ios:eas": "eas build --platform ios --profile production",
    typecheck: "tsc --noEmit"
  },
  dependencies: {
    expo: "~53.0.0",
    "expo-build-properties": "~0.14.8",
    "expo-font": "~13.3.2",
    "expo-status-bar": "~2.2.0",
    "expo-sqlite": "~15.2.0",
    "expo-notifications": "~0.31.0",
    "expo-file-system": "~18.1.0",
    "expo-sharing": "~13.1.0",
    "expo-document-picker": "~13.1.0",
    "expo-store-review": "~8.1.0",
    "expo-tracking-transparency": "~5.2.0",
    react: "19.0.0",
    "react-native": "0.79.0",
    "react-native-google-mobile-ads": "^15.8.0",
    "@emperor/core-ads": "workspace:*",
    "@emperor/core-consent": "workspace:*",
    "@emperor/core-storage": "workspace:*",
    "@emperor/core-backup": "workspace:*",
    "@emperor/core-notifications": "workspace:*",
    "@emperor/core-crosspromo": "workspace:*",
    "@emperor/core-review": "workspace:*"
  },
  devDependencies: {
    "@types/react": "~19.0.0",
    typescript: "^5.7.2"
  }
};
fs.writeFileSync(path.join(appDir, "package.json"), JSON.stringify(pkgJson, null, 2) + "\n", "utf8");

// 2. app.config.ts (Expo CNG with AdMob, ATT, Android Auto Backup, iCloud)
const appConfigTs = `import type { ExpoConfig } from "expo/config";

const IS_PROD = process.env.APP_ENV === "production";

const config: ExpoConfig = {
  name: "${app.name}",
  slug: "${app.slug}",
  version: "${app.release.versionName}",
  orientation: "portrait",
  icon: "./assets/icon.png",
  userInterfaceStyle: "${app.designIdentity.surfaceTheme === "adaptive" ? "automatic" : app.designIdentity.surfaceTheme}",
  ios: {
    bundleIdentifier: "${app.iosBundleId}",
    supportsTablet: true,
    infoPlist: {
      NSUserTrackingUsageDescription:
        "Allow tracking to deliver more relevant ads and keep ${app.name} 100% free.",
      ITSAppUsesNonExemptEncryption: false
    }
  },
  android: {
    package: "${app.androidPackage}",
    versionCode: ${app.release.versionCode},
    allowBackup: true,
    edgeToEdgeEnabled: true,
    adaptiveIcon: {
      foregroundImage: "./assets/adaptive-icon.png",
      backgroundColor: "${app.designIdentity.primaryColor}"
    }
  },
  web: {
    bundler: "metro",
    output: "single"
  },
  plugins: [
    ["./plugins/withShortCxxDir", { appId: "${app.id}" }],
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
          "Allow tracking to keep ${app.name} free with relevant ads."
      }
    ],
    [
      "react-native-google-mobile-ads",
      {
        androidAppId: IS_PROD
          ? "${app.admob.android.appId}"
          : "ca-app-pub-3940256099942544~3347511713",
        iosAppId: IS_PROD
          ? "${app.admob.ios.appId}"
          : "ca-app-pub-3940256099942544~1458002511",
        delayAppMeasurementInit: true
      }
    ]
  ],
  extra: {
    appId: "${app.id}",
    studio: "${cfg.studioName}",
    privacyPolicyUrl: "${app.storeListing.privacyPolicyUrl}",
    crossPromoFeedUrl: "${cfg.websiteUrl}/portfolio/feed.json"
  }
};

export default config;
`;
fs.writeFileSync(path.join(appDir, "app.config.ts"), appConfigTs, "utf8");

// 3. eas.json (Save EAS Free Tier strictly for iOS builds; Android builds locally on Windows!)
const easJson = {
  cli: { version: ">= 13.0.0" },
  build: {
    development: {
      developmentClient: true,
      distribution: "internal",
      env: { APP_ENV: "development" }
    },
    preview: {
      distribution: "internal",
      env: { APP_ENV: "preview" }
    },
    production: {
      env: { APP_ENV: "production" },
      android: { buildType: "app-bundle" },
      ios: { resourceClass: "m-medium" }
    }
  }
};
fs.writeFileSync(path.join(appDir, "eas.json"), JSON.stringify(easJson, null, 2) + "\n", "utf8");

// 3b. metro.config.js (monorepo workspace watch + dual web/native entry resolution)
const metroConfigJs = `const path = require("path");
const { getDefaultConfig } = require("expo/metro-config");

const projectRoot = __dirname;
const monorepoRoot = path.resolve(projectRoot, "../..");
const relFromMono = path.relative(monorepoRoot, projectRoot).replace(/\\\\/g, "/");

const config = getDefaultConfig(projectRoot);
config.watchFolders = Array.from(new Set([...(config.watchFolders || []), monorepoRoot]));
config.server = {
  ...(config.server || {}),
  unstable_serverRoot: projectRoot
};

const prevResolve = config.resolver.resolveRequest;
config.resolver.resolveRequest = (context, moduleName, platform) => {
  const normalized = moduleName.replace(/\\\\/g, "/");
  if (normalized === \`./\${relFromMono}/index.ts\` || normalized === \`\${relFromMono}/index.ts\`) {
    return (prevResolve ?? context.resolveRequest)(context, "./index.ts", platform);
  }
  return (prevResolve ?? context.resolveRequest)(context, moduleName, platform);
};

module.exports = config;
`;
fs.writeFileSync(path.join(appDir, "metro.config.js"), metroConfigJs, "utf8");

// 3c. plugins/withShortCxxDir.js (prevents Windows 260-char Ninja/CMake path errors)
const cxxPluginJs = `const { withAppBuildGradle } = require("expo/config-plugins");

module.exports = function withShortCxxDir(config, props = {}) {
  const appId = props.appId || config.extra?.appId || "app";
  return withAppBuildGradle(config, (modConfig) => {
    const contents = modConfig.modResults.contents;
    if (contents.includes("buildStagingDirectory")) return modConfig;
    const snippet = [
      "    externalNativeBuild {",
      "        cmake {",
      \`            buildStagingDirectory file("../../../../.cxx/\${appId}")\`,
      "        }",
      "    }",
      ""
    ].join("\\n");
    modConfig.modResults.contents = contents.replace(
      /android\\s*\\{\\r?\\n/,
      (match) => \`\${match}\${snippet}\`
    );
    return modConfig;
  });
};
`;
fs.writeFileSync(path.join(appDir, "plugins", "withShortCxxDir.js"), cxxPluginJs, "utf8");

// 4. Unique Theme Tokens & App Spec Blueprint (Anti-Clone Identity)
const themeTs = `export const APP_THEME = {
  id: "${app.id}",
  name: "${app.name}",
  archetype: "${app.designIdentity.archetype}",
  navigationPattern: "${app.designIdentity.navigationPattern}",
  colors: {
    primary: "${app.designIdentity.primaryColor}",
    secondary: "${app.designIdentity.secondaryColor}",
    accent: "${app.designIdentity.accentColor}",
    surfaceTheme: "${app.designIdentity.surfaceTheme}"
  }
} as const;
`;
fs.writeFileSync(path.join(appDir, "src", "theme.ts"), themeTs, "utf8");

const readmeMd = `# #${app.id} — ${app.name}

> ${app.tagline}

- **Category:** ${app.category} | **Wave:** ${app.wave}
- **Android Package:** \`${app.androidPackage}\`
- **iOS Bundle ID:** \`${app.iosBundleId}\`
- **Design Archetype:** ${app.designIdentity.archetype} (\`${app.designIdentity.navigationPattern}\`)
- **Backup Strategy:** \`${app.backupStrategy.tier}\`

## Real-World Use Cases
${app.realUseCases.map((u) => `- ${u}`).join("\n")}

## Core Offline Features
${app.coreFeatures.map((f) => `- ${f}`).join("\n")}

## AdMob Monetization Plan
- **Formats:** ${app.admob.formats.join(", ")}
- **Rewarded Hook:** ${app.admob.rewardedHook}
- **Interstitial Trigger:** ${app.admob.interstitialTrigger} (Cooldown: ${app.admob.interstitialCooldownSec}s)
`;
fs.writeFileSync(path.join(appDir, "README.md"), readmeMd, "utf8");

console.log(`[scaffold] Created Expo app scaffold at ${appDir}`);
