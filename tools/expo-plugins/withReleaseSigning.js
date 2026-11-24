const fs = require("fs");
const path = require("path");
const { withAppBuildGradle } = require("expo/config-plugins");

/**
 * Shared Expo Config Plugin: withReleaseSigning
 *
 * Replaces Android release `signingConfigs.debug` with a real upload keystore from
 * git-ignored `secrets/signing.json` + `secrets/<slug>.keystore` (or environment variables).
 *
 * Behavior:
 * - If a valid release keystore exists (via env vars or `secrets/signing.json`), wires
 *   `signingConfigs.release` into `android/app/build.gradle`.
 * - If `APP_ENV=production` and NO keystore is configured, throws immediately so a
 *   debug-signed AAB can NEVER be uploaded to Google Play.
 * - In local dev/QA builds without a keystore, leaves `signingConfigs.debug` safely untouched.
 */
function resolveSigningConfig(monorepoRoot, appSlug, defaultAlias) {
  const envStorePath = process.env.EMPEROR_KEYSTORE_PATH;
  const envStorePassword = process.env.EMPEROR_STORE_PASSWORD;
  const envKeyAlias = process.env.EMPEROR_KEY_ALIAS || defaultAlias;
  const envKeyPassword = process.env.EMPEROR_KEY_PASSWORD || envStorePassword;

  if (envStorePath && envStorePassword && envKeyAlias && envKeyPassword) {
    const absPath = path.isAbsolute(envStorePath)
      ? envStorePath
      : path.resolve(monorepoRoot, envStorePath);
    if (fs.existsSync(absPath)) {
      return {
        storeFile: absPath,
        storePassword: envStorePassword,
        keyAlias: envKeyAlias,
        keyPassword: envKeyPassword
      };
    }
  }

  const secretsDir = path.join(monorepoRoot, "secrets");
  const signingJsonPath = path.join(secretsDir, "signing.json");
  if (!fs.existsSync(signingJsonPath)) {
    return null;
  }

  const parsed = JSON.parse(fs.readFileSync(signingJsonPath, "utf8"));
  const entry = (parsed.apps && parsed.apps[appSlug]) || parsed.default || null;
  if (!entry || !entry.storeFile || !entry.storePassword || !entry.keyAlias) {
    return null;
  }

  const absStoreFile = path.isAbsolute(entry.storeFile)
    ? entry.storeFile
    : path.resolve(secretsDir, entry.storeFile);

  if (!fs.existsSync(absStoreFile)) {
    return null;
  }

  return {
    storeFile: absStoreFile,
    storePassword: String(entry.storePassword),
    keyAlias: String(entry.keyAlias),
    keyPassword: String(entry.keyPassword || entry.storePassword)
  };
}

function escapeGroovy(str) {
  return String(str).replace(/\\/g, "/").replace(/"/g, '\\"').replace(/\$/g, "\\$");
}

module.exports = function withReleaseSigning(config, props = {}) {
  const appSlug = props.appSlug || config.slug || "app";
  const defaultAlias = props.keystoreAlias || `emperor_${appSlug.replace(/-/g, "_")}`;
  const isProd = process.env.APP_ENV === "production";

  return withAppBuildGradle(config, (modConfig) => {
    const projectRoot = modConfig.modRequest.projectRoot;
    const monorepoRoot = path.resolve(projectRoot, "../..");
    const signing = resolveSigningConfig(monorepoRoot, appSlug, defaultAlias);

    if (!signing) {
      if (isProd) {
        throw new Error(
          `[withReleaseSigning] APP_ENV=production requires a release upload keystore for "${appSlug}". ` +
            `Create secrets/${appSlug}.keystore + secrets/signing.json (see docs/MONETIZATION_AND_COMPLIANCE.md).`
        );
      }
      return modConfig;
    }

    let contents = modConfig.modResults.contents;
    if (!contents.includes("release {\n            storeFile")) {
      const releaseConfigBlock = [
        "        release {",
        `            storeFile file("${escapeGroovy(signing.storeFile)}")`,
        `            storePassword "${escapeGroovy(signing.storePassword)}"`,
        `            keyAlias "${escapeGroovy(signing.keyAlias)}"`,
        `            keyPassword "${escapeGroovy(signing.keyPassword)}"`,
        "        }"
      ].join("\n");

      contents = contents.replace(
        /(signingConfigs\s*\{[\s\S]*?debug\s*\{[\s\S]*?\})/,
        `$1\n${releaseConfigBlock}`
      );
    }

    contents = contents.replace(
      /(buildTypes\s*\{[\s\S]*?release\s*\{[\s\S]*?signingConfig\s+)signingConfigs\.debug/,
      "$1signingConfigs.release"
    );

    modConfig.modResults.contents = contents;
    return modConfig;
  });
};
