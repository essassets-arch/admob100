import * as fs from "node:fs";
import * as path from "node:path";
import { bundle } from "@remotion/bundler";
import { renderStill, selectComposition } from "@remotion/renderer";
import { getLangPaths, parseLangArg, PUBLIC_DIR, ROOT_DIR, TimelineManifest } from "./common.ts";

async function main(): Promise<void> {
  const lang = parseLangArg();
  const paths = getLangPaths(lang);
  if (!fs.existsSync(paths.timelinePath)) {
    throw new Error(`Missing timeline: ${paths.timelinePath}`);
  }
  const timeline = JSON.parse(fs.readFileSync(paths.timelinePath, "utf8")) as TimelineManifest;
  const groups = timeline.beats.map((b) => b.words);
  const sampleTimeSec = Number(((timeline.beats[0].startSec + timeline.beats[0].endSec) * 0.52).toFixed(2));

  console.log(`Bundling Remotion Lookbook [${lang}]...`);
  const serveUrl = await bundle({
    entryPoint: path.join(ROOT_DIR, "src", "index.ts"),
    publicDir: PUBLIC_DIR,
  });

  const inputProps = {
    lang,
    groups,
    sampleTimeSec,
    clipFile: timeline.beats[0].clipFile,
    stickyHookText: timeline.beats[0].stickyHookText,
  };

  const composition = await selectComposition({
    serveUrl,
    id: "CaptionLookbook",
    inputProps,
  });

  fs.mkdirSync(paths.qaDir, { recursive: true });
  await renderStill({
    composition,
    serveUrl,
    output: paths.lookbookPng,
    frame: 0,
    inputProps,
  });

  console.log(`Rendered 3-Try Caption Style Lookbook [${lang}] -> ${paths.lookbookPng}`);
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
