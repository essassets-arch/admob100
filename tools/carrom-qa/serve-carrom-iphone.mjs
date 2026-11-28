import http from "node:http";
import net from "node:net";
import os from "node:os";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(__dirname, "../..");

const PORT = Number(process.env.CARROM_QA_PORT || 4176);
const HOST = process.env.CARROM_QA_HOST || "0.0.0.0";
const API_HOST = process.env.CARROM_API_HOST || "127.0.0.1";
const API_PORT = Number(process.env.CARROM_API_PORT || 4201);

const webGlDir = path.join(repoRoot, "unity", "games", "game_021_carrom_clash", "Builds", "WebGL");
const designBoardDir = path.join(__dirname, "design-board");

const MIME_TYPES = {
  ".html": "text/html; charset=utf-8",
  ".js": "application/javascript; charset=utf-8",
  ".wasm": "application/wasm",
  ".data": "application/octet-stream",
  ".json": "application/json; charset=utf-8",
  ".css": "text/css; charset=utf-8",
  ".png": "image/png",
  ".svg": "image/svg+xml",
  ".ttf": "font/ttf",
  ".ico": "image/x-icon",
};

function safeResolve(baseDir, rawRelPath) {
  let decoded;
  try {
    decoded = decodeURIComponent(rawRelPath);
  } catch {
    return null;
  }
  // Reject null bytes, backslashes, or traversal attempts
  if (decoded.includes("\0") || decoded.includes("\\")) return null;
  const normalized = path.posix.normalize("/" + decoded).replace(/^\/+/, "");
  const resolved = path.resolve(baseDir, normalized);
  const baseWithSep = baseDir.endsWith(path.sep) ? baseDir : baseDir + path.sep;
  if (resolved !== baseDir && !resolved.startsWith(baseWithSep)) return null;
  return resolved;
}

function serveStaticFile(res, baseDir, relPath) {
  const fullPath = safeResolve(baseDir, relPath);
  if (!fullPath) {
    res.writeHead(400, { "Content-Type": "text/plain" });
    res.end("Bad path");
    return;
  }
  if (!fs.existsSync(fullPath) || fs.statSync(fullPath).isDirectory()) {
    res.writeHead(404, { "Content-Type": "text/plain" });
    res.end("Not found");
    return;
  }

  let ext = path.extname(fullPath).toLowerCase();
  const headers = {
    "X-Content-Type-Options": "nosniff",
    "Cache-Control": ext === ".html" ? "no-cache" : "public, max-age=300",
  };

  if (ext === ".gz") {
    headers["Content-Encoding"] = "gzip";
    ext = path.extname(fullPath.slice(0, -3)).toLowerCase();
  } else if (ext === ".br") {
    headers["Content-Encoding"] = "br";
    ext = path.extname(fullPath.slice(0, -3)).toLowerCase();
  }

  headers["Content-Type"] = MIME_TYPES[ext] || "application/octet-stream";
  res.writeHead(200, headers);
  fs.createReadStream(fullPath).pipe(res);
}

function proxyHttpToApi(req, res) {
  const forwardHeaders = { ...req.headers };
  forwardHeaders.host = `${API_HOST}:${API_PORT}`;
  forwardHeaders["x-forwarded-for"] = req.socket.remoteAddress || "127.0.0.1";
  forwardHeaders["x-forwarded-proto"] = "http";

  const proxyReq = http.request(
    {
      hostname: API_HOST,
      port: API_PORT,
      path: req.url,
      method: req.method,
      headers: forwardHeaders,
      timeout: 10_000,
    },
    (proxyRes) => {
      res.writeHead(proxyRes.statusCode || 502, proxyRes.headers);
      proxyRes.pipe(res);
    }
  );

  proxyReq.on("timeout", () => {
    proxyReq.destroy();
    if (!res.headersSent) {
      res.writeHead(504, { "Content-Type": "application/json" });
      res.end(JSON.stringify({ statusCode: 504, code: "UPSTREAM_TIMEOUT", message: "Carrom API timed out." }));
    }
  });

  proxyReq.on("error", () => {
    if (!res.headersSent) {
      res.writeHead(502, { "Content-Type": "application/json" });
      res.end(JSON.stringify({ statusCode: 502, code: "UPSTREAM_UNAVAILABLE", message: "Carrom API unreachable on :4201." }));
    }
  });

  req.pipe(proxyReq);
}

const server = http.createServer((req, res) => {
  const urlStr = req.url || "/";
  const pathname = urlStr.split("?")[0];

  if (pathname.startsWith("/v1/") || pathname === "/health" || pathname === "/ready") {
    proxyHttpToApi(req, res);
    return;
  }

  if (pathname === "/design-board" || pathname === "/design-board/") {
    serveStaticFile(res, designBoardDir, "index.html");
    return;
  }
  if (pathname.startsWith("/design-board/")) {
    serveStaticFile(res, designBoardDir, pathname.slice("/design-board/".length));
    return;
  }

  // Serve Unity WebGL build at `/` (with clean fallback to design-board if WebGL not built yet)
  if (!fs.existsSync(path.join(webGlDir, "index.html"))) {
    serveStaticFile(res, designBoardDir, pathname === "/" ? "index.html" : pathname.slice(1));
    return;
  }

  const rel = pathname === "/" ? "index.html" : pathname.slice(1);
  serveStaticFile(res, webGlDir, rel);
});

// Hardened WebSocket Upgrade Proxy strictly for `/v1/ws/carrom` -> 127.0.0.1:4201
server.on("upgrade", (req, socket, head) => {
  const urlStr = req.url || "";
  const pathname = urlStr.split("?")[0];
  const upgradeHdr = String(req.headers.upgrade || "").toLowerCase();
  const wsKey = req.headers["sec-websocket-key"];

  if (pathname !== "/v1/ws/carrom" || upgradeHdr !== "websocket" || typeof wsKey !== "string" || !wsKey) {
    socket.write("HTTP/1.1 400 Bad Request\r\nConnection: close\r\n\r\n");
    socket.destroy();
    return;
  }

  const upstream = net.createConnection({ host: API_HOST, port: API_PORT });
  upstream.setTimeout(10_000, () => {
    upstream.destroy();
    socket.destroy();
  });

  upstream.on("connect", () => {
    upstream.setTimeout(0);
    const lines = [`GET ${urlStr} HTTP/1.1`, `Host: ${API_HOST}:${API_PORT}`];
    for (const [k, v] of Object.entries(req.headers)) {
      if (k.toLowerCase() === "host" || v === undefined) continue;
      if (Array.isArray(v)) {
        for (const item of v) lines.push(`${k}: ${item}`);
      } else {
        lines.push(`${k}: ${v}`);
      }
    }
    lines.push(`X-Forwarded-For: ${req.socket.remoteAddress || "127.0.0.1"}`);
    lines.push("X-Forwarded-Proto: http");
    upstream.write(lines.join("\r\n") + "\r\n\r\n");
    if (head && head.length > 0) upstream.write(head);
    upstream.pipe(socket);
    socket.pipe(upstream);
  });

  upstream.on("error", () => {
    socket.write("HTTP/1.1 502 Bad Gateway\r\nConnection: close\r\n\r\n");
    socket.destroy();
  });
  socket.on("error", () => upstream.destroy());
});

server.listen(PORT, HOST, () => {
  console.log(
    `[Carrom Clash QA Proxy] Listening on http://${HOST}:${PORT}/ -> WebGL (${webGlDir}) + API proxy (http://${API_HOST}:${API_PORT})`
  );
  console.log(`[Carrom Clash QA Proxy] Desktop: http://127.0.0.1:${PORT}/`);
  if (HOST === "0.0.0.0") {
    const nets = os.networkInterfaces();
    for (const [name, addrs] of Object.entries(nets)) {
      for (const addr of addrs || []) {
        if (addr.family === "IPv4" && !addr.internal && !addr.address.startsWith("169.254.")) {
          console.log(`[Carrom Clash QA Proxy] Mobile Wi-Fi (${name}): http://${addr.address}:${PORT}/`);
        }
      }
    }
  }
});
