import fs from "node:fs";
import path from "node:path";
import Ajv2020 from "ajv/dist/2020.js";
import addFormats from "ajv-formats";
import { loadAllManifests, REGISTRY_DIR, REPO_ROOT } from "./catalog-data.js";
import { listRegisteredMotifs } from "./icon-engine.js";

const schemaPath = path.join(REGISTRY_DIR, "schema", "app_manifest.schema.json");
const schema = JSON.parse(fs.readFileSync(schemaPath, "utf8"));

const AjvCtor = (Ajv2020 as any).default ?? Ajv2020;
const addFormatsFn = (addFormats as any).default ?? addFormats;
const ajv = new AjvCtor({ allErrors: true });
addFormatsFn(ajv);
const validateSchema = ajv.compile(schema);

const apps = loadAllManifests();
const errors: string[] = [];
const warnings: string[] = [];

if (apps.length !== 100) {
  errors.push(`Expected exactly 100 app manifests, found ${apps.length}.`);
}

const seenIds = new Set<string>();
const seenSlugs = new Set<string>();
const seenAndroidPkgs = new Set<string>();
const seenIosBundles = new Set<string>();
const seenPlayTitles = new Set<string>();
const seenMotifs = new Set<string>();
const knownMotifs = new Set(listRegisteredMotifs());

for (let i = 1; i <= 100; i++) {
  const expectedId = String(i).padStart(3, "0");
  if (!apps.some((a) => a.id === expectedId)) {
    errors.push(`Missing manifest for ID ${expectedId}.`);
  }
}

let pngReadyCount = 0;

for (const app of apps) {
  const ok = validateSchema(app);
  if (!ok) {
    for (const err of validateSchema.errors ?? []) {
      errors.push(`[${app.id} ${app.slug}] Schema ${err.instancePath || "/"}: ${err.message}`);
    }
  }

  const checkDup = (set: Set<string>, val: string, label: string) => {
    if (set.has(val)) errors.push(`[${app.id}] Duplicate ${label}: "${val}"`);
    set.add(val);
  };

  checkDup(seenIds, app.id, "id");
  checkDup(seenSlugs, app.slug, "slug");
  checkDup(seenAndroidPkgs, app.androidPackage, "androidPackage");
  checkDup(seenIosBundles, app.iosBundleId, "iosBundleId");
  checkDup(seenPlayTitles, app.storeListing.playTitle.toLowerCase(), "playTitle");
  checkDup(seenMotifs, app.designIdentity.iconMotif, "iconMotif");

  if (!knownMotifs.has(app.designIdentity.iconMotif)) {
    errors.push(`[${app.id}] Unregistered iconMotif "${app.designIdentity.iconMotif}"`);
  }

  if (app.storeListing.playTitle.length > 30) {
    errors.push(`[${app.id}] playTitle exceeds 30 chars (${app.storeListing.playTitle.length}): "${app.storeListing.playTitle}"`);
  }
  if (app.storeListing.playShortDescription.length > 80) {
    errors.push(`[${app.id}] playShortDescription exceeds 80 chars (${app.storeListing.playShortDescription.length})`);
  }
  if (app.storeListing.appStoreSubtitle.length > 30) {
    errors.push(`[${app.id}] appStoreSubtitle exceeds 30 chars (${app.storeListing.appStoreSubtitle.length})`);
  }

  const pngAbs = path.join(REPO_ROOT, app.assets.iconPngPath);
  if (fs.existsSync(pngAbs)) {
    pngReadyCount++;
  } else {
    warnings.push(`[${app.id}] Missing rendered PNG icon: ${app.assets.iconPngPath}`);
  }
}

console.log(`[validate] Checked ${apps.length} manifests | Unique motifs: ${seenMotifs.size}/100 | PNG icons on disk: ${pngReadyCount}/100`);

if (warnings.length > 0) {
  console.log(`[validate] Warnings (${warnings.length}): run "pnpm run gen:logos" to render missing PNG icons.`);
}

if (errors.length > 0) {
  console.error(`\n[validate] FAILED with ${errors.length} error(s):`);
  for (const e of errors.slice(0, 40)) console.error(`  - ${e}`);
  process.exit(1);
}

console.log("[validate] ALL 100 MANIFESTS PASSED STRICT SCHEMA & ANTI-COLLISION CHECKS.");
