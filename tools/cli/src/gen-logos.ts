import fs from "node:fs";
import path from "node:path";
import { Resvg } from "@resvg/resvg-js";
import {
  APPS_REGISTRY_DIR,
  getManifestFilename,
  loadAllManifests,
  REPO_ROOT
} from "./catalog-data.js";
import { renderAppIconSvg } from "./icon-engine.js";

const apps = loadAllManifests();
if (apps.length === 0) {
  console.error("[gen:logos] No manifests found. Run seed first.");
  process.exit(1);
}

let rendered = 0;
const startedAt = Date.now();

for (const app of apps) {
  const svgAbs = path.join(REPO_ROOT, app.assets.iconSvgPath);
  const pngAbs = path.join(REPO_ROOT, app.assets.iconPngPath);
  fs.mkdirSync(path.dirname(svgAbs), { recursive: true });

  const svg = renderAppIconSvg(app);
  fs.writeFileSync(svgAbs, svg, "utf8");

  const resvg = new Resvg(svg, {
    fitTo: { mode: "width", value: 1024 }
  });
  const pngBuffer = resvg.render().asPng();
  fs.writeFileSync(pngAbs, pngBuffer);

  if (!app.assets.iconReady) {
    app.assets.iconReady = true;
    const manifestPath = path.join(APPS_REGISTRY_DIR, getManifestFilename(app.id, app.slug));
    fs.writeFileSync(manifestPath, JSON.stringify(app, null, 2) + "\n", "utf8");
  }
  rendered++;
}

const sec = ((Date.now() - startedAt) / 1000).toFixed(2);
console.log(`[gen:logos] Rendered ${rendered} bespoke SVG + 1024x1024 PNG logos in ${sec}s -> assets_store/`);
