import { spawn, execFile } from "node:child_process";
import { promisify } from "node:util";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import { fileURLToPath } from "node:url";

const execFileAsync = promisify(execFile);
const __dirname = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(__dirname, "../..");
const apiDir = path.join(repoRoot, "services", "carrom-aws-api");
const outDir = path.join(__dirname, "logs");
fs.mkdirSync(outDir, { recursive: true });

const apiProc = spawn(process.execPath, [path.join(apiDir, "dist", "index.js")], {
  cwd: apiDir,
  env: {
    ...process.env,
    NODE_ENV: "development",
    PORT: "4201",
    HOST: "127.0.0.1",
    ALLOW_DEV_OAUTH_TOKENS: "true",
  },
  stdio: ["ignore", "pipe", "pipe"],
});

const proxyProc = spawn(process.execPath, [path.join(__dirname, "serve-carrom-iphone.mjs")], {
  cwd: __dirname,
  env: {
    ...process.env,
    CARROM_QA_PORT: "4176",
    CARROM_QA_HOST: "127.0.0.1",
    CARROM_API_HOST: "127.0.0.1",
    CARROM_API_PORT: "4201",
  },
  stdio: ["ignore", "pipe", "pipe"],
});

async function waitForOk(url, timeoutMs = 10000) {
  const start = Date.now();
  while (Date.now() - start < timeoutMs) {
    try {
      const r = await fetch(url);
      if (r.ok) return r;
    } catch {}
    await new Promise((r) => setTimeout(r, 200));
  }
  throw new Error(`Timed out waiting for ${url}`);
}

const tempProfile = fs.mkdtempSync(path.join(os.tmpdir(), "carrom-webgl-"));
const chromePath = "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe";
const shotPath = path.join(outDir, "live_webgl_4176_boot.png");

try {
  await waitForOk("http://127.0.0.1:4176/health");

  // Verify Unity WebGL HTML + Gzip WASM response headers on port 4176
  const htmlRes = await fetch("http://127.0.0.1:4176/");
  const html = await htmlRes.text();
  if (!html.includes("WebGL.loader.js")) {
    throw new Error("Port 4176 did not serve Unity WebGL index.html");
  }

  const wasmHead = await fetch("http://127.0.0.1:4176/Build/WebGL.wasm.gz", { method: "HEAD" });
  const ce = wasmHead.headers.get("content-encoding");
  const ct = wasmHead.headers.get("content-type");
  if (ce !== "gzip" || !ct?.includes("application/wasm")) {
    throw new Error(`Unexpected WASM headers: Content-Encoding=${ce} Content-Type=${ct}`);
  }

  await execFileAsync(
    chromePath,
    [
      "--headless=new",
      "--use-gl=angle",
      "--use-angle=swiftshader",
      "--enable-unsafe-swiftshader",
      "--no-first-run",
      "--disable-extensions",
      "--hide-scrollbars",
      `--user-data-dir=${tempProfile}`,
      "--force-device-scale-factor=2",
      "--window-size=430,932",
      "--virtual-time-budget=12000",
      `--screenshot=${shotPath}`,
      "http://127.0.0.1:4176/",
    ],
    { timeout: 40000 }
  );

  const stat = fs.statSync(shotPath);
  console.log(
    `WEBGL_4176_BOOT_OK wasmHeader=${ce}/${ct} screenshot=${shotPath} (${stat.size} bytes)`
  );
} finally {
  apiProc.kill("SIGTERM");
  proxyProc.kill("SIGTERM");
  fs.rmSync(tempProfile, { recursive: true, force: true });
}
