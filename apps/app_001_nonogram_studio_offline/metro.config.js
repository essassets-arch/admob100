const path = require("path");
const { getDefaultConfig } = require("expo/metro-config");

const projectRoot = __dirname;
const monorepoRoot = path.resolve(projectRoot, "../..");
const relFromMono = path.relative(monorepoRoot, projectRoot).replace(/\\/g, "/");

const config = getDefaultConfig(projectRoot);
config.watchFolders = Array.from(new Set([...(config.watchFolders || []), monorepoRoot]));
config.server = {
  ...(config.server || {}),
  unstable_serverRoot: projectRoot
};

const prevResolve = config.resolver.resolveRequest;
config.resolver.resolveRequest = (context, moduleName, platform) => {
  const normalized = moduleName.replace(/\\/g, "/");
  if (normalized === `./${relFromMono}/index.ts` || normalized === `${relFromMono}/index.ts`) {
    return (prevResolve ?? context.resolveRequest)(context, "./index.ts", platform);
  }
  return (prevResolve ?? context.resolveRequest)(context, moduleName, platform);
};

module.exports = config;
