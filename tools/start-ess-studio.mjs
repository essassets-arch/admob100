/**
 * ESS Consolidated Studio Local Orchestrator (`tools/start-ess-studio.mjs`).
 *
 * Launches the complete ONE AWS Master Super Admin + Platform Core + Fault-Isolated Game Pods stack:
 *   1. ESS Platform Core API       -> http://127.0.0.1:4250
 *   2. ESS Master Super Admin UI   -> http://127.0.0.1:3300
 *   3. InkClash Nonogram Pod API   -> http://127.0.0.1:4200
 *   4. Carrom Clash Pod API        -> http://127.0.0.1:4201
 *   5. InkClash Nonogram WebGL     -> http://127.0.0.1:4175
 *   6. Carrom Clash WebGL          -> http://127.0.0.1:4176
 *
 * NOTE: Legacy apps/inkclash-admin (:4300) is superseded by :3300 and intentionally NOT started here.
 */
import { spawn } from "node:child_process";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(__dirname, "..");
const isWin = process.platform === "win32";
const pnpmCmd = isWin ? "pnpm.cmd" : "pnpm";
const nodeCmd = process.execPath;

const sharedEnv = {
  ...process.env,
  PLATFORM_CORE_URL: process.env.PLATFORM_CORE_URL || "http://127.0.0.1:4250",
  ESS_INTERNAL_SERVICE_KEY:
    process.env.ESS_INTERNAL_SERVICE_KEY || "dev-only-ess-internal-pod-hmac-key-2026",
};

const processes = [
  {
    name: "core-api:4250",
    cmd: pnpmCmd,
    args: ["--filter", "@emperor/ess-platform-core-api", "exec", "tsx", "src/index.ts"],
    env: { ...sharedEnv, PORT: "4250", HOST: "127.0.0.1" },
  },
  {
    name: "super-admin:3300",
    cmd: pnpmCmd,
    args: ["--filter", "@emperor/ess-super-admin", "exec", "vite", "--host", "127.0.0.1", "--port", "3300", "--strictPort"],
    env: { ...sharedEnv },
  },
  {
    name: "nonogram-pod:4200",
    cmd: pnpmCmd,
    args: ["--filter", "@emperor/nonogram-aws-api", "exec", "tsx", "src/index.ts"],
    env: { ...sharedEnv, PORT: "4200", HOST: "127.0.0.1" },
  },
  {
    name: "carrom-pod:4201",
    cmd: pnpmCmd,
    args: ["--filter", "@emperor/carrom-aws-api", "exec", "tsx", "src/index.ts"],
    env: { ...sharedEnv, PORT: "4201", HOST: "127.0.0.1" },
  },
  {
    name: "nonogram-webgl:4175",
    cmd: nodeCmd,
    args: [path.join(repoRoot, "tools", "nonogram-duel-qa", "serve-unity-iphone.mjs")],
    env: { ...sharedEnv, WEBGL_PORT: "4175", API_UPSTREAM_PORT: "4200", PLATFORM_CORE_PORT: "4250" },
  },
  {
    name: "carrom-webgl:4176",
    cmd: nodeCmd,
    args: [path.join(repoRoot, "tools", "carrom-qa", "serve-carrom-iphone.mjs")],
    env: { ...sharedEnv, CARROM_QA_PORT: "4176", CARROM_API_PORT: "4201", PLATFORM_CORE_PORT: "4250" },
  },
];

const children = [];

for (const spec of processes) {
  const child = spawn(spec.cmd, spec.args, {
    cwd: repoRoot,
    env: spec.env,
    shell: isWin && spec.cmd.endsWith(".cmd"),
    stdio: ["ignore", "pipe", "pipe"],
  });
  children.push(child);

  const prefix = `[${spec.name}]`;
  child.stdout?.on("data", (chunk) => {
    for (const line of chunk.toString("utf8").split(/\r?\n/)) {
      if (line.trim()) console.log(`${prefix} ${line}`);
    }
  });
  child.stderr?.on("data", (chunk) => {
    for (const line of chunk.toString("utf8").split(/\r?\n/)) {
      if (line.trim()) console.error(`${prefix} ${line}`);
    }
  });
  child.on("exit", (code, sig) => {
    console.log(`${prefix} exited (code=${code}, signal=${sig})`);
  });
}

console.log("=======================================================================");
console.log(" ESS UNIFIED 100-GAME STUDIO STACK STARTED");
console.log("  - ONE AWS Master Super Admin : http://127.0.0.1:3300/");
console.log("  - Platform Core API          : http://127.0.0.1:4250/health");
console.log("  - InkClash Nonogram (#001)   : http://127.0.0.1:4175/  (Pod :4200)");
console.log("  - Carrom Clash (#021)        : http://127.0.0.1:4176/  (Pod :4201)");
console.log("=======================================================================");

function shutdown(signal) {
  console.log(`[start-ess-studio] Received ${signal}, shutting down all 6 studio services...`);
  for (const child of children) {
    if (!child.killed) {
      try {
        child.kill("SIGTERM");
      } catch {
        // ignore
      }
    }
  }
  setTimeout(() => process.exit(0), 1500).unref();
}

process.on("SIGINT", () => shutdown("SIGINT"));
process.on("SIGTERM", () => shutdown("SIGTERM"));
