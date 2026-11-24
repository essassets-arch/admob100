const { withAppBuildGradle } = require("expo/config-plugins");

/**
 * Keeps Android CMake/Ninja staging paths well below Windows' 260-char MAX_PATH
 * while staying cleanly inside the gitignored monorepo `.cxx/<appId>` directory.
 */
module.exports = function withShortCxxDir(config, props = {}) {
  const appId = props.appId || config.extra?.appId || "app";
  return withAppBuildGradle(config, (modConfig) => {
    const contents = modConfig.modResults.contents;
    if (contents.includes("buildStagingDirectory")) {
      return modConfig;
    }

    const snippet = [
      "    externalNativeBuild {",
      "        cmake {",
      `            buildStagingDirectory file("../../../../.cxx/${appId}")`,
      "        }",
      "    }",
      ""
    ].join("\n");

    modConfig.modResults.contents = contents.replace(
      /android\s*\{\r?\n/,
      (match) => `${match}${snippet}`
    );
    return modConfig;
  });
};
