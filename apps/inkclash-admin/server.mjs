import http from "node:http";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const publicDir = path.join(__dirname, "public");
const PORT = Number(process.env.ADMIN_PORT || "4300");
const API_HOST = process.env.API_UPSTREAM_HOST || "127.0.0.1";
const API_PORT = Number(process.env.API_UPSTREAM_PORT || "4200");

function proxyToApi(req, res) {
  const upstream = http.request(
    {
      hostname: API_HOST,
      port: API_PORT,
      path: req.url,
      method: req.method,
      headers: {
        ...req.headers,
        host: `${API_HOST}:${API_PORT}`,
      },
      timeout: 10000,
    },
    (upRes) => {
      res.writeHead(upRes.statusCode || 502, upRes.headers);
      upRes.pipe(res);
    },
  );

  upstream.on("error", (err) => {
    if (!res.headersSent) {
      res.writeHead(502, { "Content-Type": "application/json" });
      res.end(JSON.stringify({ statusCode: 502, code: "API_UNREACHABLE", message: err.message }));
    }
  });
  req.pipe(upstream);
}

const server = http.createServer((req, res) => {
  const urlPath = decodeURIComponent((req.url || "/").split("?")[0]);
  if (urlPath === "/") {
    res.writeHead(302, { Location: process.env.ESS_SUPER_ADMIN_URL || "http://127.0.0.1:3300/" });
    res.end("Consolidated into ESS Master Super Admin at http://127.0.0.1:3300/");
    return;
  }
  if (urlPath.startsWith("/v1/") || urlPath === "/health") {
    proxyToApi(req, res);
    return;
  }

  const target = urlPath === "/" ? "index.html" : urlPath.replace(/^\/+/, "");
  const fullPath = path.resolve(publicDir, target);
  if (!fullPath.startsWith(publicDir) || !fs.existsSync(fullPath)) {
    res.writeHead(404, { "Content-Type": "text/plain" });
    res.end("Not Found");
    return;
  }

  const ext = path.extname(fullPath).toLowerCase();
  const mime = ext === ".html" ? "text/html; charset=utf-8" : ext === ".css" ? "text/css" : "application/javascript";
  res.writeHead(200, { "Content-Type": mime, "Cache-Control": "no-cache" });
  fs.createReadStream(fullPath).pipe(res);
});

server.listen(PORT, "127.0.0.1", () => {
  console.log(`[InkClash Founder Admin Panel] Running at http://127.0.0.1:${PORT}/ (proxying /v1/* -> http://${API_HOST}:${API_PORT})`);
});
