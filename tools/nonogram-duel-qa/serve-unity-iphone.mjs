import http from "node:http";
import net from "node:net";
import fs from "node:fs";
import path from "node:path";
import os from "node:os";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const webglDir = path.resolve(__dirname, "../../unity/games/game_001_nonogram_duel_studio/Builds/WebGL");
const assetsDir = path.resolve(__dirname, "../../assets_store/001_nonogram_studio_offline");
const models3dDir = path.resolve(assetsDir, "models_3d");
const port = Number(process.env.WEBGL_PORT || "4175");
const apiHost = process.env.API_UPSTREAM_HOST || "127.0.0.1";
const apiPort = Number(process.env.API_UPSTREAM_PORT || "4200");
const coreHost = process.env.PLATFORM_CORE_HOST || "127.0.0.1";
const corePort = Number(process.env.PLATFORM_CORE_PORT || "4250");

function normalizeUrlPath(rawUrl) {
  const pathPart = (rawUrl || "/").split("?")[0];
  let decoded;
  try {
    decoded = decodeURIComponent(pathPart);
  } catch {
    return null;
  }
  const normalized = path.posix.normalize(decoded);
  const hadTraversal = /(^|\/)\.\.(\/|$)/.test(decoded);
  return { decoded, normalized, hadTraversal };
}

function isPlatformCorePath(urlPath) {
  return (
    urlPath.startsWith("/v1/public/games/") ||
    urlPath.startsWith("/v1/public/audio/") ||
    urlPath.startsWith("/v1/games/") ||
    urlPath.startsWith("/v1/auth/platform/")
  );
}

function isApiHttpPath(urlPath) {
  return urlPath === "/health" || urlPath === "/ready" || urlPath === "/v1" || urlPath.startsWith("/v1/");
}

function isApiWsPath(urlPath) {
  return urlPath.startsWith("/v1/ws/");
}

function sanitizeHeaderValue(val) {
  return String(val ?? "").replace(/[\r\n]+/g, " ").trim();
}

function proxyHttpUpstream(req, res, targetHost, targetPort, overridePath) {
  const headers = { ...req.headers };
  const clientIp = req.socket?.remoteAddress || "";
  headers.host = `${targetHost}:${targetPort}`;
  if (req.headers.host) headers["x-forwarded-host"] = sanitizeHeaderValue(req.headers.host);
  headers["x-forwarded-proto"] = "http";
  if (clientIp) {
    headers["x-forwarded-for"] = headers["x-forwarded-for"]
      ? `${sanitizeHeaderValue(headers["x-forwarded-for"])}, ${clientIp}`
      : clientIp;
  }

  const proxyReq = http.request(
    {
      hostname: targetHost,
      port: targetPort,
      path: overridePath || req.url || "/",
      method: req.method || "GET",
      headers,
    },
    (proxyRes) => {
      res.writeHead(proxyRes.statusCode || 502, proxyRes.headers);
      proxyRes.pipe(res);
    },
  );

  proxyReq.setTimeout(15000, () => {
    proxyReq.destroy(new Error("Upstream API request timeout"));
  });

  proxyReq.on("error", () => {
    if (!res.headersSent) {
      res.writeHead(502, { "Content-Type": "application/json; charset=utf-8" });
      res.end(
        JSON.stringify({
          statusCode: 502,
          code: "UPSTREAM_UNAVAILABLE",
          message: `Upstream server (${targetHost}:${targetPort}) is unavailable.`,
        }),
      );
    } else if (!res.destroyed) {
      res.destroy();
    }
  });

  req.on("aborted", () => {
    if (!proxyReq.destroyed) proxyReq.destroy();
  });
  res.on("close", () => {
    if (!res.writableEnded && !proxyReq.destroyed) proxyReq.destroy();
  });

  req.pipe(proxyReq);
}

function proxyWebSocketUpgrade(req, clientSocket, head) {
  const rawUrl = req.url || "/";
  if (/[\r\n]/.test(rawUrl)) {
    clientSocket.write("HTTP/1.1 400 Bad Request\r\nConnection: close\r\n\r\n");
    clientSocket.destroy();
    return;
  }

  if (String(req.headers.upgrade || "").toLowerCase() !== "websocket") {
    clientSocket.write("HTTP/1.1 400 Bad Request\r\nConnection: close\r\n\r\n");
    clientSocket.destroy();
    return;
  }

  const parsedPath = normalizeUrlPath(rawUrl);
  if (!parsedPath || parsedPath.hadTraversal) {
    clientSocket.write("HTTP/1.1 400 Bad Request\r\nConnection: close\r\n\r\n");
    clientSocket.destroy();
    return;
  }

  if (!isApiWsPath(parsedPath.normalized)) {
    clientSocket.write("HTTP/1.1 404 Not Found\r\nConnection: close\r\n\r\n");
    clientSocket.destroy();
    return;
  }

  const upstreamSocket = net.connect({ host: apiHost, port: apiPort });
  let connected = false;

  const cleanup = () => {
    if (!clientSocket.destroyed) clientSocket.destroy();
    if (!upstreamSocket.destroyed) upstreamSocket.destroy();
  };

  upstreamSocket.setTimeout(10000, () => {
    if (!connected && clientSocket.writable) {
      clientSocket.write("HTTP/1.1 504 Gateway Timeout\r\nConnection: close\r\n\r\n");
    }
    cleanup();
  });

  upstreamSocket.on("connect", () => {
    connected = true;
    if (clientSocket.destroyed) {
      upstreamSocket.destroy();
      return;
    }
    clientSocket.setTimeout(0);
    upstreamSocket.setTimeout(0);
    clientSocket.setNoDelay(true);
    upstreamSocket.setNoDelay(true);

    const lines = [`${req.method || "GET"} ${rawUrl} HTTP/1.1`];
    const rawHeaders = req.rawHeaders || [];
    let hasHost = false;
    let existingForwardedFor = "";
    for (let i = 0; i + 1 < rawHeaders.length; i += 2) {
      const name = rawHeaders[i];
      const lower = name.toLowerCase();
      const val = sanitizeHeaderValue(rawHeaders[i + 1]);
      if (lower === "host") {
        lines.push(`Host: ${apiHost}:${apiPort}`);
        hasHost = true;
      } else if (lower === "x-forwarded-host" || lower === "x-forwarded-proto") {
        continue;
      } else if (lower === "x-forwarded-for") {
        existingForwardedFor = existingForwardedFor ? `${existingForwardedFor}, ${val}` : val;
      } else {
        lines.push(`${name}: ${val}`);
      }
    }
    if (!hasHost) {
      lines.push(`Host: ${apiHost}:${apiPort}`);
    }
    if (req.headers.host) lines.push(`X-Forwarded-Host: ${sanitizeHeaderValue(req.headers.host)}`);
    lines.push("X-Forwarded-Proto: http");
    const clientIp = req.socket?.remoteAddress || "";
    if (clientIp || existingForwardedFor) {
      const xff = existingForwardedFor && clientIp
        ? `${existingForwardedFor}, ${clientIp}`
        : existingForwardedFor || clientIp;
      lines.push(`X-Forwarded-For: ${xff}`);
    }

    upstreamSocket.write(`${lines.join("\r\n")}\r\n\r\n`);
    if (head && head.length > 0) {
      upstreamSocket.write(head);
    }

    clientSocket.pipe(upstreamSocket);
    upstreamSocket.pipe(clientSocket);
  });

  upstreamSocket.on("error", () => {
    if (!connected && clientSocket.writable) {
      clientSocket.write("HTTP/1.1 502 Bad Gateway\r\nConnection: close\r\n\r\n");
    }
    cleanup();
  });

  clientSocket.on("error", cleanup);
  clientSocket.on("close", () => {
    if (!upstreamSocket.destroyed) upstreamSocket.end();
  });
  upstreamSocket.on("close", () => {
    if (!clientSocket.destroyed) clientSocket.end();
  });
}

const BASE_MIME = {
  ".html": "text/html; charset=utf-8",
  ".js": "application/javascript; charset=utf-8",
  ".css": "text/css; charset=utf-8",
  ".wasm": "application/wasm",
  ".data": "application/octet-stream",
  ".symbols.json": "application/json",
  ".json": "application/json",
  ".png": "image/png",
  ".ico": "image/x-icon",
  ".svg": "image/svg+xml",
  ".wav": "audio/wav",
  ".glb": "model/gltf-binary",
  ".gltf": "model/gltf+json",
};

function getLanIp() {
  const nets = os.networkInterfaces();
  for (const name of Object.keys(nets)) {
    if (/vEthernet|Loopback|Virtual/i.test(name)) continue;
    for (const netInfo of nets[name] || []) {
      if (netInfo.family === "IPv4" && !netInfo.internal && !netInfo.address.startsWith("169.254.")) {
        return netInfo.address;
      }
    }
  }
  return "127.0.0.1";
}

function buildIphoneWrapperHtml() {
  const buildDir = path.join(webglDir, "Build");
  const files = fs.existsSync(buildDir) ? fs.readdirSync(buildDir) : [];
  const loader = files.find((f) => f.endsWith(".loader.js")) || "WebGL.loader.js";
  const data = files.find((f) => /\.data(\.gz|\.br)?$/.test(f)) || "WebGL.data.gz";
  const framework = files.find((f) => /\.framework\.js(\.gz|\.br)?$/.test(f)) || "WebGL.framework.js.gz";
  const wasm = files.find((f) => /\.wasm(\.gz|\.br)?$/.test(f)) || "WebGL.wasm.gz";
  const buildStamp = fs.existsSync(path.join(buildDir, data))
    ? Math.floor(fs.statSync(path.join(buildDir, data)).mtimeMs)
    : Date.now();

  return `<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1.0, maximum-scale=1.0, user-scalable=no, viewport-fit=cover" />
  <meta name="mobile-web-app-capable" content="yes" />
  <meta name="apple-mobile-web-app-capable" content="yes" />
  <meta name="apple-mobile-web-app-status-bar-style" content="black-translucent" />
  <meta name="apple-mobile-web-app-title" content="InkClash" />
  <link rel="apple-touch-icon" href="/studio-icon.png" />
  <link rel="icon" type="image/png" href="/studio-icon.png" />
  <title>InkClash: Kyoto Sumi & Washi Nonogram</title>
  <style>
    html, body {
      margin: 0; padding: 0; width: 100%; height: 100dvh;
      overflow: hidden; background: #F5EFE2;
      font-family: -apple-system, BlinkMacSystemFont, "SF Pro Rounded", sans-serif;
      touch-action: none; -webkit-user-select: none; user-select: none;
      -webkit-tap-highlight-color: transparent;
    }
    #stage {
      position: fixed; inset: 0;
      padding-top: env(safe-area-inset-top);
      padding-bottom: env(safe-area-inset-bottom);
      display: flex; align-items: center; justify-content: center;
      background: #161B26;
    }
    #unity-canvas {
      width: 100%; height: 100%; max-width: 560px; max-height: 100%;
      background: #F5EFE2; display: block; touch-action: none;
      -webkit-tap-highlight-color: transparent;
    }
    #loader {
      position: fixed; inset: 0; z-index: 20;
      display: flex; flex-direction: column; align-items: center; justify-content: center;
      background: linear-gradient(180deg, #F5EFE2 0%, #EAE0CC 100%);
      color: #161B26; padding: 24px; text-align: center;
    }
    #loader img { width: 108px; height: 108px; object-fit: contain; margin-bottom: 14px; }
    #loader h1 { font-size: 22px; font-weight: 800; margin: 0 0 6px; letter-spacing: -0.02em; }
    #loader p { font-size: 13px; color: #5B4E3C; margin: 0 0 20px; font-weight: 600; }
    .bar-wrap { width: 240px; height: 12px; background: #D9CCB5; border-radius: 99px; overflow: hidden; }
    #bar-fill { width: 4%; height: 100%; background: linear-gradient(90deg, #1E40AF, #D99B26); transition: width 0.15s ease; }
    #pct { margin-top: 10px; font-size: 12px; font-weight: 700; color: #1E40AF; }
  </style>
</head>
<body>
  <div id="loader">
    <img src="/studio-icon.png" alt="InkClash: Kyoto Washi Nonogram" />
    <h1>InkClash</h1>
    <p>Entering the Kyoto Sumi &amp; Washi Atelier &middot; Loading 3D Ink Masters...</p>
    <div class="bar-wrap"><div id="bar-fill"></div></div>
    <div id="pct">0%</div>
  </div>
  <div id="stage">
    <canvas id="unity-canvas" tabindex="-1"></canvas>
  </div>
  <script src="/Build/${loader}?v=${buildStamp}"></script>
  <script>
    const canvas = document.getElementById("unity-canvas");
    const bar = document.getElementById("bar-fill");
    const pct = document.getElementById("pct");
    const loaderEl = document.getElementById("loader");

    createUnityInstance(canvas, {
      dataUrl: "/Build/${data}?v=${buildStamp}",
      frameworkUrl: "/Build/${framework}?v=${buildStamp}",
      codeUrl: "/Build/${wasm}?v=${buildStamp}",
      streamingAssetsUrl: "StreamingAssets",
      companyName: "Emperor Smart Solutions",
      productName: "InkClash",
      productVersion: "4.1.${buildStamp}",
      cacheControl: () => "no-store",
      matchWebGLToCanvasSize: true,
      devicePixelRatio: Math.min(window.devicePixelRatio || 1, 2),
    }, (progress) => {
      const p = Math.round(progress * 100);
      bar.style.width = Math.max(4, p) + "%";
      pct.textContent = p + "%";
    }).then(() => {
      loaderEl.style.display = "none";
    }).catch((err) => {
      pct.style.color = "#D63344";
      pct.textContent = "Load Error: " + err;
    });
  </script>
</body>
</html>`;
}

const server = http.createServer((req, res) => {
  const parsedPath = normalizeUrlPath(req.url || "/");
  if (!parsedPath) {
    res.writeHead(400, { "Content-Type": "text/plain; charset=utf-8" });
    res.end("Bad Request");
    return;
  }

  const urlPath = parsedPath.normalized;
  if (parsedPath.hadTraversal) {
    res.writeHead(404, { "Content-Type": "text/plain; charset=utf-8" });
    res.end("Not found");
    return;
  }

  if (isPlatformCorePath(urlPath)) {
    const rewritten = (req.url || "/").startsWith("/v1/auth/platform/")
      ? (req.url || "/").replace("/v1/auth/platform/", "/v1/auth/")
      : req.url || "/";
    proxyHttpUpstream(req, res, coreHost, corePort, rewritten);
    return;
  }

  if (isApiHttpPath(urlPath)) {
    proxyHttpUpstream(req, res, apiHost, apiPort, req.url || "/");
    return;
  }

  if (urlPath === "/studio-icon.png" || urlPath === "/favicon.ico") {
    const iconPath = path.join(assetsDir, "icons_3d/icon_duel_crest.png");
    if (fs.existsSync(iconPath)) {
      res.writeHead(200, { "Content-Type": "image/png", "Cache-Control": "public, max-age=3600" });
      fs.createReadStream(iconPath).pipe(res);
      return;
    }
  }

  if (urlPath.startsWith("/models/characters/")) {
    const fileName = urlPath.slice("/models/characters/".length);
    if (!/^[a-z0-9_]+\.glb$/i.test(fileName)) {
      res.writeHead(400, { "Content-Type": "text/plain; charset=utf-8" });
      res.end("Invalid model name");
      return;
    }
    const modelPath = path.resolve(models3dDir, fileName);
    const modelBoundary = models3dDir.endsWith(path.sep) ? models3dDir : `${models3dDir}${path.sep}`;
    if (!modelPath.startsWith(modelBoundary) || !fs.existsSync(modelPath) || fs.statSync(modelPath).isDirectory()) {
      res.writeHead(404, { "Content-Type": "text/plain; charset=utf-8" });
      res.end("Model not found");
      return;
    }
    const stat = fs.statSync(modelPath);
    res.writeHead(200, {
      "Content-Type": "model/gltf-binary",
      "Content-Length": stat.size,
      "Cache-Control": "public, max-age=86400",
    });
    if (req.method === "HEAD") {
      res.end();
      return;
    }
    fs.createReadStream(modelPath).pipe(res);
    return;
  }

  if (urlPath === "/" || urlPath === "/index.html") {
    if (!fs.existsSync(path.join(webglDir, "Build"))) {
      res.writeHead(503, { "Content-Type": "text/plain; charset=utf-8" });
      res.end("Unity WebGL build not found yet at Builds/WebGL/Build.");
      return;
    }
    res.writeHead(200, { "Content-Type": "text/html; charset=utf-8", "Cache-Control": "no-cache" });
    res.end(buildIphoneWrapperHtml());
    return;
  }

  const safeRel = path.normalize(urlPath).replace(/^(\.\.[/\\])+/, "").replace(/^[/\\]+/, "");
  const fullPath = path.resolve(webglDir, safeRel);
  const webglBoundary = webglDir.endsWith(path.sep) ? webglDir : `${webglDir}${path.sep}`;
  if (!fullPath.startsWith(webglBoundary) || !fs.existsSync(fullPath) || fs.statSync(fullPath).isDirectory()) {
    res.writeHead(404, { "Content-Type": "text/plain" });
    res.end("Not found");
    return;
  }

  const stat = fs.statSync(fullPath);
  const headers = { "Cache-Control": "no-cache", "Content-Length": stat.size };
  let innerName = fullPath;
  if (fullPath.endsWith(".gz")) {
    headers["Content-Encoding"] = "gzip";
    innerName = fullPath.slice(0, -3);
  } else if (fullPath.endsWith(".br")) {
    headers["Content-Encoding"] = "br";
    innerName = fullPath.slice(0, -3);
  }

  const ext = path.extname(innerName).toLowerCase();
  headers["Content-Type"] = BASE_MIME[ext] || "application/octet-stream";

  res.writeHead(200, headers);
  if (req.method === "HEAD") {
    res.end();
    return;
  }
  fs.createReadStream(fullPath).pipe(res);
});

server.on("upgrade", proxyWebSocketUpgrade);

server.listen(port, "0.0.0.0", () => {
  const lan = getLanIp();
  console.log(`[#001 Unity 6.3 WebGL iPhone Server] PC Preview:     http://127.0.0.1:${port}/`);
  console.log(`[#001 Unity 6.3 WebGL iPhone Server] iPhone Safari:  http://${lan}:${port}/`);
  console.log(`[#001 Unity 6.3 WebGL iPhone Server] Pod API/WS:     http://${apiHost}:${apiPort}`);
  console.log(`[#001 Unity 6.3 WebGL iPhone Server] Platform Core:  http://${coreHost}:${corePort}`);
});
