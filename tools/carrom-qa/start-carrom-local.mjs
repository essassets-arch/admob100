import { spawn } from "node:child_process";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(__dirname, "../..");
const apiDir = path.join(repoRoot, "services", "carrom-aws-api");

console.log("[Carrom Clash Local] Starting isolated API (:4201) + WebGL/Proxy (:4176)...");
console.log("[Carrom Clash Local] Ports 4175 & 4200 (InkClash) are strictly untouched.");

const apiProc = spawn(process.execPath, [path.join(apiDir, "dist", "index.js")], {
  cwd: apiDir,
  env: {
    ...process.env,
    NODE_ENV: "development",
    PORT: "4201",
    HOST: "127.0.0.1",
    ALLOW_DEV_OAUTH_TOKENS: "true",
  },
  stdio: "inherit",
});

const proxyProc = spawn(process.execPath, [path.join(__dirname, "serve-carrom-iphone.mjs")], {
  cwd: __dirname,
  env: {
    ...process.env,
    CARROM_QA_PORT: process.env.CARROM_QA_PORT || "4176",
    CARROM_QA_HOST: process.env.CARROM_QA_HOST || "0.0.0.0",
    CARROM_API_HOST: "127.0.0.1",
    CARROM_API_PORT: "4201",
  },
  stdio: "inherit",
});

function shutdown(sig) {
  console.log(`\n[Carrom Clash Local] Shutting down (${sig})...`);
  apiProc.kill("SIGTERM");
  proxyProc.kill("SIGTERM");
  process.exit(0);
}

process.on("SIGINT", () => shutdown("SIGINT"));
process.on("SIGTERM", () => shutdown("SIGTERM"));
