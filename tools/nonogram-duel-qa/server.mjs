import http from "node:http";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const publicDir = path.join(__dirname, "public");
const assetsStoreDir = path.resolve(__dirname, "../../assets_store/001_nonogram_studio_offline");
const port = Number(process.env.PORT || "4174");

const MIME = {
  ".html": "text/html; charset=utf-8",
  ".js": "application/javascript; charset=utf-8",
  ".mjs": "application/javascript; charset=utf-8",
  ".css": "text/css; charset=utf-8",
  ".svg": "image/svg+xml",
  ".png": "image/png",
  ".jpg": "image/jpeg",
  ".wav": "audio/wav",
  ".json": "application/json; charset=utf-8",
};

function serveFile(res, rootDir, relPath) {
  const safePath = path.normalize(relPath).replace(/^(\.\.[/\\])+/, "");
  const fullPath = path.join(rootDir, safePath);
  if (!fullPath.startsWith(rootDir) || !fs.existsSync(fullPath) || fs.statSync(fullPath).isDirectory()) {
    res.writeHead(404, { "Content-Type": "text/plain; charset=utf-8" });
    res.end("Not found");
    return;
  }
  const ext = path.extname(fullPath).toLowerCase();
  res.writeHead(200, {
    "Content-Type": MIME[ext] || "application/octet-stream",
    "Cache-Control": "no-cache",
  });
  fs.createReadStream(fullPath).pipe(res);
}

const server = http.createServer((req, res) => {
  const urlPath = (req.url || "/").split("?")[0];
  if (urlPath === "/favicon.ico") {
    return serveFile(res, assetsStoreDir, "icons_3d/icon_duel_crest.png");
  }
  if (urlPath.startsWith("/studio-assets/")) {
    const rel = urlPath.slice("/studio-assets/".length);
    return serveFile(res, assetsStoreDir, rel);
  }
  const rel = urlPath === "/" ? "/index.html" : urlPath;
  return serveFile(res, publicDir, rel);
});

server.listen(port, "127.0.0.1", () => {
  console.log(`[#001 Nonogram Duel Studio QA] Live Arena:     http://127.0.0.1:${port}/`);
  console.log(`[#001 Nonogram Duel Studio QA] 10-Screen UI:  http://127.0.0.1:${port}/design-board.html`);
  console.log(`[#001 Nonogram Duel Studio QA] Worker API:    http://127.0.0.1:8788`);
});
