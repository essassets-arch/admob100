import fs from "node:fs";
import path from "node:path";
import {
  APPS_REGISTRY_DIR,
  FULL_CATALOG_SEEDS,
  getManifestFilename,
  loadPortfolioConfig,
  seedToManifest
} from "./catalog-data.js";
import type { AppManifest } from "./types.js";

const force = process.argv.includes("--force");
const cfg = loadPortfolioConfig();
fs.mkdirSync(APPS_REGISTRY_DIR, { recursive: true });

let created = 0;
let updated = 0;

for (const seed of FULL_CATALOG_SEEDS) {
  const filename = getManifestFilename(seed.id, seed.slug);
  const fullPath = path.join(APPS_REGISTRY_DIR, filename);
  const fresh = seedToManifest(seed, cfg);

  if (!fs.existsSync(fullPath) || force) {
    fs.writeFileSync(fullPath, JSON.stringify(fresh, null, 2) + "\n", "utf8");
    created++;
  } else {
    const existing = JSON.parse(fs.readFileSync(fullPath, "utf8")) as Partial<AppManifest>;
    const merged: AppManifest = {
      ...fresh,
      engine: existing.engine ?? fresh.engine,
      status: existing.status ?? fresh.status,
      designIdentity: existing.designIdentity ?? fresh.designIdentity,
      retentionProfile: {
        ...fresh.retentionProfile,
        ...(existing.retentionProfile ?? {})
      },
      admob: existing.admob ?? fresh.admob,
      assets: existing.assets ?? fresh.assets,
      compliance: {
        ...fresh.compliance,
        ...(existing.compliance ?? {})
      },
      release: existing.release ?? fresh.release,
      metrics: existing.metrics ?? fresh.metrics
    };
    if (merged.id === "091" && merged.admob.interstitialCooldownSec < 180) {
      merged.admob.interstitialCooldownSec = 180;
    }
    fs.writeFileSync(fullPath, JSON.stringify(merged, null, 2) + "\n", "utf8");
    updated++;
  }
}

console.log(
  `[seed] Completed 100-app registry in ${APPS_REGISTRY_DIR} (created=${created}, merged=${updated}, total=${FULL_CATALOG_SEEDS.length})`
);
