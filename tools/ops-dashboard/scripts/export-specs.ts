import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { WAVE1_MASTER_UI_SPECS } from "../src/design-studio/wave1Specs.js";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(__dirname, "../../..");
const outDir = path.join(root, "design_specs");
fs.mkdirSync(outDir, { recursive: true });

const langs = new Set(WAVE1_MASTER_UI_SPECS.map((s) => s.designLanguageName));
const totalScreens = WAVE1_MASTER_UI_SPECS.reduce((n, s) => n + s.screens.length, 0);

if (WAVE1_MASTER_UI_SPECS.length !== 10 || langs.size !== 10 || totalScreens !== 30) {
  throw new Error(`Invalid Wave 1 spec counts: apps=${WAVE1_MASTER_UI_SPECS.length}, langs=${langs.size}, screens=${totalScreens}`);
}

for (const s of WAVE1_MASTER_UI_SPECS) {
  const pngAbs = path.join(root, s.iconPngPath);
  if (!fs.existsSync(pngAbs)) {
    throw new Error(`Missing PNG logo: ${pngAbs}`);
  }
}

const outPath = path.join(outDir, "wave1_master_ui_spec.json");
fs.writeFileSync(outPath, JSON.stringify(WAVE1_MASTER_UI_SPECS, null, 2) + "\n", "utf8");
console.log(
  `[design-specs] PASS: 10 unique design languages, 30 interactive screens, 10/10 PNG logos -> ${outPath}`
);
