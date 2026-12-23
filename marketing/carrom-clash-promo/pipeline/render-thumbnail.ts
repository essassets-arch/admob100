import * as path from "node:path";
import { bundle } from "@remotion/bundler";
import { renderStill, selectComposition } from "@remotion/renderer";
import { OUT_DIR, PUBLIC_DIR, ROOT_DIR } from "./common.ts";

async function main(): Promise<void> {
  const serveUrl = await bundle({
    entryPoint: path.join(ROOT_DIR, "src", "index.ts"),
    publicDir: PUBLIC_DIR,
  });
  const thumbOut = path.join(OUT_DIR, "CarromClash_Thumbnail_16x9.png");
  const thumbComp = await selectComposition({ serveUrl, id: "CarromThumbnail16x9", inputProps: {} });
  await renderStill({ composition: thumbComp, serveUrl, output: thumbOut });
  console.log(`Updated Thumbnail PNG -> ${thumbOut}`);
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
