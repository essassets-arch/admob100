import { spawn } from "node:child_process";
import fs from "node:fs";
import http from "node:http";
import os from "node:os";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(__dirname, "../..");
const apiDistEntry = path.join(repoRoot, "services", "nonogram-aws-api", "dist", "index.js");
const webglProxyEntry = path.join(__dirname, "serve-unity-iphone.mjs");
const adminPanelEntry = path.join(repoRoot, "apps", "inkclash-admin", "server.mjs");
const apiPort = Number(process.env.PORT || "4200");
const webglPort = Number(process.env.WEBGL_PORT || "4175");
const adminPort = Number(process.env.ADMIN_PORT || "4300");
const detachMode = process.argv.includes("--detach");
const logDir = fs.existsSync("D:/Unity/Cache") ? "D:/Unity/Cache" : os.tmpdir();

function getLanIp() {
  const nets = os.networkInterfaces();
  for (const name of Object.keys(nets)) {
    if (/vEthernet|Loopback|Virtual/i.test(name)) continue;
    for (const iface of nets[name] || []) {
      if (iface.family === "IPv4" && !iface.internal && !iface.address.startsWith("169.254.")) {
        return iface.address;
      }
    }
  }
  return "127.0.0.1";
}

function httpProbe(url, timeoutMs = 2000) {
  return new Promise((resolve) => {
    const req = http.get(url, (res) => {
      let body = "";
      res.on("data", (chunk) => {
        body += chunk.toString("utf8");
      });
      res.on("end", () => {
        resolve({ ok: (res.statusCode || 0) >= 200 && (res.statusCode || 0) < 300, statusCode: res.statusCode || 0, body });
      });
    });
    req.setTimeout(timeoutMs, () => {
      req.destroy();
      resolve({ ok: false, statusCode: 0, body: "timeout" });
    });
    req.on("error", () => resolve({ ok: false, statusCode: 0, body: "error" }));
  });
}

async function waitForHealth(label, url, timeoutMs = 20000) {
  const start = Date.now();
  while (Date.now() - start < timeoutMs) {
    const res = await httpProbe(url, 2000);
    if (res.ok) return res;
    await new Promise((r) => setTimeout(r, 350));
  }
  throw new Error(`${label} failed health check at ${url} within ${timeoutMs}ms`);
}

function spawnService(name, scriptPath, env, logFile) {
  if (detachMode) {
    const outFd = fs.openSync(logFile, "a");
    const child = spawn(process.execPath, [scriptPath], {
      cwd: path.dirname(scriptPath),
      env,
      detached: true,
      stdio: ["ignore", outFd, outFd],
      windowsHide: true,
    });
    child.unref();
    fs.closeSync(outFd);
    console.log(`[InkClash Local] Spawned detached ${name} (pid=${child.pid}) -> log: ${logFile}`);
    return child;
  }

  const child = spawn(process.execPath, [scriptPath], {
    cwd: path.dirname(scriptPath),
    env,
    stdio: "inherit",
    windowsHide: true,
  });
  console.log(`[InkClash Local] Started ${name} (pid=${child.pid})`);
  return child;
}

async function main() {
  if (!fs.existsSync(apiDistEntry)) {
    throw new Error(
      `Missing compiled AWS API at ${apiDistEntry}. Run: pnpm --filter @emperor/nonogram-aws-api run build`,
    );
  }
  if (!fs.existsSync(webglProxyEntry)) {
    throw new Error(`Missing WebGL proxy server at ${webglProxyEntry}`);
  }

  const children = [];

  // 1. Ensure AWS API on :4200
  const apiAlreadyUp = await httpProbe(`http://127.0.0.1:${apiPort}/health`);
  if (apiAlreadyUp.ok) {
    console.log(`[InkClash Local] AWS API already healthy on http://127.0.0.1:${apiPort}/health`);
  } else {
    const apiEnv = {
      ...process.env,
      NODE_ENV: process.env.NODE_ENV || "development",
      PORT: String(apiPort),
      HOST: process.env.HOST || "0.0.0.0",
      ALLOW_DEV_OAUTH_TOKENS: process.env.ALLOW_DEV_OAUTH_TOKENS || "true",
    };
    const child = spawnService("InkClash AWS API (:4200)", apiDistEntry, apiEnv, path.join(logDir, "inkclash-api-4200.log"));
    children.push(child);
    await waitForHealth("InkClash AWS API", `http://127.0.0.1:${apiPort}/health`, 20000);
  }

  const apiReady = await waitForHealth("InkClash AWS API /ready", `http://127.0.0.1:${apiPort}/ready`, 10000);
  console.log(`[InkClash Local] AWS API /ready -> ${apiReady.statusCode}`);

  // 2. Ensure WebGL Same-Origin Reverse-Proxy on :4175
  const webAlreadyUp = await httpProbe(`http://127.0.0.1:${webglPort}/health`);
  if (webAlreadyUp.ok) {
    console.log(`[InkClash Local] WebGL Same-Origin Proxy already healthy on http://127.0.0.1:${webglPort}/`);
  } else {
    const webEnv = {
      ...process.env,
      WEBGL_PORT: String(webglPort),
      API_UPSTREAM_HOST: process.env.API_UPSTREAM_HOST || "127.0.0.1",
      API_UPSTREAM_PORT: String(apiPort),
    };
    const child = spawnService(
      "InkClash WebGL iPhone Proxy (:4175)",
      webglProxyEntry,
      webEnv,
      path.join(logDir, "inkclash-webgl-4175.log"),
    );
    children.push(child);
    await waitForHealth("WebGL Reverse Proxy /health", `http://127.0.0.1:${webglPort}/health`, 15000);
  }

  const webRoot = await httpProbe(`http://127.0.0.1:${webglPort}/`, 3000);

  // 3. Ensure Founder LiveOps & AdMob Admin Panel on :4300
  let adminStatus = 0;
  if (fs.existsSync(adminPanelEntry)) {
    const adminAlreadyUp = await httpProbe(`http://127.0.0.1:${adminPort}/`);
    if (adminAlreadyUp.ok) {
      adminStatus = adminAlreadyUp.statusCode;
      console.log(`[InkClash Local] Founder Admin Panel already healthy on http://127.0.0.1:${adminPort}/`);
    } else {
      const adminEnv = {
        ...process.env,
        ADMIN_PORT: String(adminPort),
        API_UPSTREAM_HOST: process.env.API_UPSTREAM_HOST || "127.0.0.1",
        API_UPSTREAM_PORT: String(apiPort),
      };
      const child = spawnService(
        "InkClash Founder Admin Panel (:4300)",
        adminPanelEntry,
        adminEnv,
        path.join(logDir, "inkclash-admin-4300.log"),
      );
      children.push(child);
      const adminRes = await waitForHealth("Founder Admin Panel", `http://127.0.0.1:${adminPort}/`, 12000);
      adminStatus = adminRes.statusCode;
    }
  }

  const lanIp = getLanIp();

  console.log("\n=== InkClash (#001) Local Preview Stack Healthy ===");
  console.log(`  AWS API Health:      http://127.0.0.1:${apiPort}/health  [200 OK]`);
  console.log(`  PC WebGL Preview:    http://127.0.0.1:${webglPort}/        [${webRoot.statusCode}]`);
  console.log(`  iPhone Safari LAN:   http://${lanIp}:${webglPort}/`);
  console.log(`  Founder Admin Panel: http://127.0.0.1:${adminPort}/        [${adminStatus}]`);
  console.log(`  Room Deep Link:      http://127.0.0.1:${webglPort}/?room=INK-XXXX`);

  if (detachMode || children.length === 0) {
    process.exit(0);
  }

  const shutdown = () => {
    console.log("\n[InkClash Local] Stopping supervised services...");
    for (const c of children) {
      if (!c.killed) c.kill("SIGTERM");
    }
    process.exit(0);
  };
  process.on("SIGINT", shutdown);
  process.on("SIGTERM", shutdown);

  for (const c of children) {
    c.on("exit", (code) => {
      console.error(`[InkClash Local] Child exited with code ${code}`);
    });
  }
}

main().catch((err) => {
  console.error("[InkClash Local] Startup error:", err.message || err);
  process.exit(1);
});
