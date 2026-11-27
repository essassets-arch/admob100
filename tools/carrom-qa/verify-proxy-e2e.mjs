import { spawn } from "node:child_process";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { createRequire } from "node:module";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(__dirname, "../..");
const require = createRequire(
  path.join(repoRoot, "services", "carrom-aws-api", "package.json")
);
const WebSocket = require("ws");

const apiDir = path.join(repoRoot, "services", "carrom-aws-api");
const apiProc = spawn(
  process.execPath,
  [path.join(apiDir, "dist", "index.js")],
  {
    cwd: apiDir,
    env: {
      ...process.env,
      NODE_ENV: "development",
      PORT: "4201",
      HOST: "127.0.0.1",
      ALLOW_DEV_OAUTH_TOKENS: "true",
    },
    stdio: ["ignore", "pipe", "pipe"],
  }
);

const proxyProc = spawn(
  process.execPath,
  [path.join(__dirname, "serve-carrom-iphone.mjs")],
  {
    cwd: __dirname,
    env: {
      ...process.env,
      CARROM_QA_PORT: "4176",
      CARROM_QA_HOST: "127.0.0.1",
      CARROM_API_HOST: "127.0.0.1",
      CARROM_API_PORT: "4201",
    },
    stdio: ["ignore", "pipe", "pipe"],
  }
);

async function waitForOk(url, timeoutMs = 10000) {
  const start = Date.now();
  while (Date.now() - start < timeoutMs) {
    try {
      const res = await fetch(url);
      if (res.ok) return res;
    } catch {
      // retry
    }
    await new Promise((r) => setTimeout(r, 200));
  }
  throw new Error(`Timed out waiting for ${url}`);
}

function connectWs(url) {
  return new Promise((resolve, reject) => {
    const ws = new WebSocket(url);
    const q = [];
    const waiters = [];
    ws.on("message", (raw) => {
      const msg = JSON.parse(raw.toString("utf-8"));
      const idx = waiters.findIndex((w) => w.type === msg.type);
      if (idx >= 0) {
        const [w] = waiters.splice(idx, 1);
        clearTimeout(w.t);
        w.resolve(msg);
      } else {
        q.push(msg);
      }
    });
    ws.on("open", () => {
      resolve({
        ws,
        send: (m) => ws.send(JSON.stringify(m)),
        next: (type, ms = 4000) => {
          const i = q.findIndex((m) => m.type === type);
          if (i >= 0) return Promise.resolve(q.splice(i, 1)[0]);
          return new Promise((res, rej) => {
            const t = setTimeout(() => rej(new Error(`Timeout waiting for ${type}`)), ms);
            waiters.push({ type, resolve: res, reject: rej, t });
          });
        },
        close: () => ws.close(),
      });
    });
    ws.on("error", reject);
  });
}

try {
  const healthRes = await waitForOk("http://127.0.0.1:4176/health");
  const health = await healthRes.json();
  if (health.service !== "carrom-clash-aws-api") {
    throw new Error(`Unexpected health payload: ${JSON.stringify(health)}`);
  }

  // Verify POSIX path-traversal blocking on port 4176
  const traversalRes = await fetch("http://127.0.0.1:4176/design-board/..%5c..%5cpackage.json");
  if (traversalRes.status !== 400 && traversalRes.status !== 404) {
    throw new Error(`Path traversal was not blocked: status=${traversalRes.status}`);
  }

  // Verify Design Board served cleanly
  const boardRes = await fetch("http://127.0.0.1:4176/design-board/");
  if (!boardRes.ok) throw new Error(`Design board HTTP ${boardRes.status}`);

  // Authenticate 2 clients strictly via same-origin http://127.0.0.1:4176/v1/auth/guest
  const [p1, p2] = await Promise.all(
    ["proxy-p1", "proxy-p2"].map(async (dk, idx) => {
      const r = await fetch("http://127.0.0.1:4176/v1/auth/guest", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ deviceKey: dk, displayName: `ProxyStriker_${idx + 1}`, countryCode: "IN" }),
      });
      if (!r.ok) throw new Error(`Auth failed: ${r.status}`);
      return r.json();
    })
  );

  // Open 2 simultaneous WebSockets strictly through same-origin ws://127.0.0.1:4176/v1/ws/carrom
  const [c1, c2] = await Promise.all([
    connectWs(`ws://127.0.0.1:4176/v1/ws/carrom?token=${encodeURIComponent(p1.accessToken)}`),
    connectWs(`ws://127.0.0.1:4176/v1/ws/carrom?token=${encodeURIComponent(p2.accessToken)}`),
  ]);

  await Promise.all([c1.next("WELCOME"), c2.next("WELCOME")]);
  c1.send({ type: "CREATE_ROOM", mode: "classic_queen", playerCount: 2 });
  const created = await c1.next("ROOM_CREATED");
  c2.send({ type: "JOIN_ROOM", roomCode: created.roomCode });
  await Promise.all([c1.next("MATCH_STARTED"), c2.next("MATCH_STARTED")]);

  c1.send({
    type: "SUBMIT_SHOT",
    strikerSlideMicro: 150000,
    aimDirXMicro: -140000,
    aimDirYMicro: 990000,
    powerMicro: 900000,
  });
  const [s1, s2] = await Promise.all([c1.next("SHOT_RESULT"), c2.next("SHOT_RESULT")]);
  if (s1.outcome.stateHash !== s2.outcome.stateHash) {
    throw new Error("Proxy WS stateHash mismatch!");
  }

  c1.close();
  c2.close();
  console.log(
    `PROXY_4176_E2E_OK room=${created.roomCode} collisions=${s1.outcome.pieceCollisions} hash=${s1.outcome.stateHash}`
  );
} finally {
  apiProc.kill("SIGTERM");
  proxyProc.kill("SIGTERM");
}
