import * as fs from "node:fs";
import * as path from "node:path";
import { bundle } from "@remotion/bundler";
import { renderMedia, selectComposition } from "@remotion/renderer";
import { BUILD_DIR, getLangPaths, parseLangArg, PUBLIC_DIR, ROOT_DIR, TimelineManifest } from "./common.ts";
import { CaptionStylePreset } from "../src/CapCutCaptions.tsx";

async function main(): Promise<void> {
  const lang = parseLangArg();
  const paths = getLangPaths(lang);
  const positional = process.argv.slice(2).filter((a) => !a.startsWith("--") && a !== "hi" && a !== "en");
  const styleArg = (positional[0] as CaptionStylePreset) || (lang === "hi" ? "indic-dual-tone" : "highlight-box");
  if (!fs.existsSync(paths.timelinePath)) {
    throw new Error(`Missing timeline: ${paths.timelinePath}`);
  }
  const timeline = JSON.parse(fs.readFileSync(paths.timelinePath, "utf8")) as TimelineManifest;

  for (const b of timeline.beats.slice(0, 4)) {
    const clipPath = path.join(PUBLIC_DIR, "clips", b.clipFile);
    if (!fs.existsSync(clipPath)) {
      throw new Error(`Missing captured gameplay clip: ${clipPath}`);
    }
  }

  fs.mkdirSync(BUILD_DIR, { recursive: true });
  const rawRender = paths.rawRenderMp4;

  console.log(`Bundling Remotion composition [${lang}] (captionStyle=${styleArg}, duration=${timeline.totalDurationSec}s)...`);
  const serveUrl = await bundle({
    entryPoint: path.join(ROOT_DIR, "src", "index.ts"),
    publicDir: PUBLIC_DIR,
  });

  const inputProps = {
    ...timeline,
    lang,
    captionStyle: styleArg,
  };

  const composition = await selectComposition({
    serveUrl,
    id: "CarromPromo",
    inputProps,
  });

  await renderMedia({
    composition,
    serveUrl,
    codec: "h264",
    crf: 15,
    pixelFormat: "yuv420p",
    outputLocation: rawRender,
    inputProps,
    concurrency: 4,
    onProgress: ({ progress }) => {
      if (Math.round(progress * 100) % 20 === 0) {
        process.stdout.write(`\r  Rendering frames: ${Math.round(progress * 100)}%`);
      }
    },
  });
  console.log(`\nRendered raw Remotion master -> ${rawRender}`);
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
