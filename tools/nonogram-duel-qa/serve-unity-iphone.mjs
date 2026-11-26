import http from "node:http";
import fs from "node:fs";
import path from "node:path";
import os from "node:os";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const webglDir = path.resolve(__dirname, "../../unity/games/game_001_nonogram_duel_studio/Builds/WebGL");
const assetsDir = path.resolve(__dirname, "../../assets_store/001_nonogram_studio_offline");
const port = Number(process.env.WEBGL_PORT || "4175");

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
};

function getLanIp() {
  const nets = os.networkInterfaces();
  for (const name of Object.keys(nets)) {
    if (/vEthernet|Loopback|Virtual/i.test(name)) continue;
    for (const net of nets[name] || []) {
      if (net.family === "IPv4" && !net.internal && !net.address.startsWith("169.254.")) {
        return net.address;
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
  <meta name="apple-mobile-web-app-title" content="Nonogram Duel" />
  <link rel="apple-touch-icon" href="/studio-icon.png" />
  <link rel="icon" type="image/png" href="/studio-icon.png" />
  <title>#001 Nonogram Duel Studio — Unity 6.3 on iPhone</title>
  <style>
    html, body {
      margin: 0; padding: 0; width: 100%; height: 100dvh;
      overflow: hidden; background: #F6F7FA;
      font-family: -apple-system, BlinkMacSystemFont, "SF Pro Rounded", sans-serif;
      touch-action: none; -webkit-user-select: none; user-select: none;
      -webkit-tap-highlight-color: transparent;
    }
    #stage {
      position: fixed; inset: 0;
      padding-top: env(safe-area-inset-top);
      padding-bottom: env(safe-area-inset-bottom);
      display: flex; align-items: center; justify-content: center;
      background: #0F172A;
    }
    #unity-canvas {
      width: 100%; height: 100%; max-width: 560px; max-height: 100%;
      background: #F6F7FA; display: block; touch-action: none;
      -webkit-tap-highlight-color: transparent;
    }
    #loader {
      position: fixed; inset: 0; z-index: 20;
      display: flex; flex-direction: column; align-items: center; justify-content: center;
      background: linear-gradient(180deg, #F6F7FA 0%, #E8EEF8 100%);
      color: #0F172A; padding: 24px; text-align: center;
    }
    #loader img { width: 108px; height: 108px; object-fit: contain; margin-bottom: 14px; }
    #loader h1 { font-size: 22px; font-weight: 800; margin: 0 0 6px; letter-spacing: -0.02em; }
    #loader p { font-size: 13px; color: #475569; margin: 0 0 20px; font-weight: 600; }
    .bar-wrap { width: 240px; height: 12px; background: #CBD5E1; border-radius: 99px; overflow: hidden; }
    #bar-fill { width: 4%; height: 100%; background: linear-gradient(90deg, #2563EB, #059669); transition: width 0.15s ease; }
    #pct { margin-top: 10px; font-size: 12px; font-weight: 700; color: #2563EB; }
  </style>
</head>
<body>
  <div id="loader">
    <img src="/studio-icon.png" alt="Nonogram Duel Studio" />
    <h1>Nonogram Duel Studio</h1>
    <p>Unity 6.3 LTS Engine &middot; Loading 34 Sculpted 3D Assets &amp; 18 SFX...</p>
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
      productName: "Nonogram Duel Studio",
      productVersion: "2.0.${buildStamp}",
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
      pct.style.color = "#E11D48";
      pct.textContent = "Load Error: " + err;
    });
  </script>
</body>
</html>`;
}

const server = http.createServer((req, res) => {
  const urlPath = decodeURIComponent((req.url || "/").split("?")[0]);

  if (urlPath === "/studio-icon.png" || urlPath === "/favicon.ico") {
    const iconPath = path.join(assetsDir, "icons_3d/icon_duel_crest.png");
    if (fs.existsSync(iconPath)) {
      res.writeHead(200, { "Content-Type": "image/png", "Cache-Control": "public, max-age=3600" });
      fs.createReadStream(iconPath).pipe(res);
      return;
    }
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

  const safeRel = path.normalize(urlPath).replace(/^(\.\.[/\\])+/, "");
  const fullPath = path.join(webglDir, safeRel);
  if (!fullPath.startsWith(webglDir) || !fs.existsSync(fullPath) || fs.statSync(fullPath).isDirectory()) {
    res.writeHead(404, { "Content-Type": "text/plain" });
    res.end("Not found");
    return;
  }

  const stat = fs.statSync(fullPath);
  let headers = { "Cache-Control": "no-cache", "Content-Length": stat.size };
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

server.listen(port, "0.0.0.0", () => {
  const lan = getLanIp();
  console.log(`[#001 Unity 6.3 WebGL iPhone Server] PC Preview:     http://127.0.0.1:${port}/`);
  console.log(`[#001 Unity 6.3 WebGL iPhone Server] iPhone Safari:  http://${lan}:${port}/`);
  console.log(`[#001 Unity 6.3 WebGL iPhone Server] Serving Dir:    ${webglDir}`);
});
