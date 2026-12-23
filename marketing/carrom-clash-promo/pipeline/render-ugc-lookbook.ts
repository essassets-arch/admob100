import * as fs from "node:fs";
import * as path from "node:path";
import { bundle } from "@remotion/bundler";
import { renderStill, selectComposition } from "@remotion/renderer";
import { PUBLIC_DIR, QA_DIR, ROOT_DIR } from "./common.ts";
import type { UgcTimelineManifest } from "./build-ugc-timeline.ts";

async function main(): Promise<void> {
  const timelinePath = path.join(QA_DIR, "ugc9x16", "timeline.json");
  if (!fs.existsSync(timelinePath)) throw new Error(`Missing timeline: ${timelinePath}`);
  const timeline = JSON.parse(fs.readFileSync(timelinePath, "utf8")) as UgcTimelineManifest;

  console.log("Bundling Remotion UgcCaptionLookbook...");
  const serveUrl = await bundle({
    entryPoint: path.join(ROOT_DIR, "src", "index.ts"),
    publicDir: PUBLIC_DIR,
  });

  const inputProps = { beats: timeline.beats };
  const composition = await selectComposition({
    serveUrl,
    id: "UgcCaptionLookbook",
    inputProps,
  });

  const outPng = path.join(QA_DIR, "ugc9x16", "lookbook_3tries.png");
  await renderStill({
    composition,
    serveUrl,
    output: outPng,
    frame: 0,
    inputProps,
  });

  console.log(`Rendered 3-Try UGC Caption Lookbook -> ${outPng}`);
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
