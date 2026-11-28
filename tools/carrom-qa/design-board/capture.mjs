import http from "node:http";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import { execFile } from "node:child_process";
import { promisify } from "node:util";
import { fileURLToPath } from "node:url";

const execFileAsync = promisify(execFile);
const __dirname = path.dirname(fileURLToPath(import.meta.url));
const outDir = path.join(__dirname, "renders");
const studioAssetsDir = path.resolve(__dirname, "..", "..", "..", "assets_store", "021_carrom_clash");
fs.mkdirSync(outDir, { recursive: true });

const mimeTypes = {
  ".html": "text/html; charset=utf-8",
  ".json": "application/json; charset=utf-8",
  ".ttf": "font/ttf",
  ".svg": "image/svg+xml",
  ".png": "image/png",
  ".jpg": "image/jpeg",
};

const server = http.createServer((req, res) => {
  const cleanUrl = (req.url || "/").split("?")[0];
  let filePath = null;

  if (cleanUrl.startsWith("/studio-assets/")) {
    const relAsset = cleanUrl.slice("/studio-assets/".length);
    const resolved = path.resolve(studioAssetsDir, relAsset);
    if (resolved.startsWith(studioAssetsDir) && fs.existsSync(resolved) && fs.statSync(resolved).isFile()) {
      filePath = resolved;
    }
  } else {
    const rel = cleanUrl === "/" ? "index.html" : cleanUrl.replace(/^\/+/, "");
    const resolved = path.resolve(__dirname, rel);
    if (resolved.startsWith(__dirname) && fs.existsSync(resolved) && fs.statSync(resolved).isFile()) {
      filePath = resolved;
    }
  }

  if (!filePath) {
    res.writeHead(404);
    res.end("Not Found");
    return;
  }
  const ext = path.extname(filePath).toLowerCase();
  res.writeHead(200, { "Content-Type": mimeTypes[ext] || "application/octet-stream" });
  fs.createReadStream(filePath).pipe(res);
});

await new Promise((resolve) => server.listen(0, "127.0.0.1", resolve));
const { port } = server.address();
const baseUrl = `http://127.0.0.1:${port}`;
const chromePath = "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe";

const targets = [
  { name: "00_master_design_board.png", url: `${baseUrl}/`, w: 1520, h: 2420, dpr: 1 },
  { name: "01_Home_Lobby_Hub.png", url: `${baseUrl}/?screen=01`, w: 430, h: 932, dpr: 2 },
  { name: "02_Matchmaking_VS_Clash.png", url: `${baseUrl}/?screen=02`, w: 430, h: 932, dpr: 2 },
  { name: "03_Live_Carrom_Board_HUD.png", url: `${baseUrl}/?screen=03`, w: 430, h: 932, dpr: 2 },
  { name: "04_Victory_Podium_Rematch.png", url: `${baseUrl}/?screen=04`, w: 430, h: 932, dpr: 2 },
  { name: "05_Trick_Shot_Saga_Map.png", url: `${baseUrl}/?screen=05`, w: 430, h: 932, dpr: 2 },
  { name: "06_Armory_Strikers_Boards.png", url: `${baseUrl}/?screen=06`, w: 430, h: 932, dpr: 2 },
];

const tempRoot = fs.mkdtempSync(path.join(os.tmpdir(), "carrom-design-"));

try {
  for (const t of targets) {
    const dest = path.join(outDir, t.name);
    const profileDir = path.join(tempRoot, t.name.replace(".png", ""));
    await execFileAsync(
      chromePath,
      [
        "--headless=new",
        "--disable-gpu",
        "--no-first-run",
        "--no-default-browser-check",
        "--disable-extensions",
        "--hide-scrollbars",
        `--user-data-dir=${profileDir}`,
        `--force-device-scale-factor=${t.dpr}`,
        `--window-size=${t.w},${t.h}`,
        "--virtual-time-budget=3000",
        `--screenshot=${dest}`,
        t.url,
      ],
      { timeout: 30000 }
    );
    const stat = fs.statSync(dest);
    console.log(`Captured ${t.name} (${stat.size} bytes)`);
  }
} finally {
  server.close();
  fs.rmSync(tempRoot, { recursive: true, force: true });
}
