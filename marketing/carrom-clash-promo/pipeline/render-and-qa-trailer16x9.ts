import * as fs from "node:fs";
import * as path from "node:path";
import { bundle } from "@remotion/bundler";
import { renderMedia, renderStill, selectComposition } from "@remotion/renderer";
import { BUILD_DIR, FFMPEG_BIN, FFPROBE_BIN, getGeminiClient, OUT_DIR, PUBLIC_DIR, QA_DIR, ROOT_DIR, runCommand } from "./common.ts";

async function measureAudio(mp4Path: string): Promise<{
  lufs: number | null;
  peak: number | null;
  silenceSec: number;
  durationSec: number;
}> {
  const { stderr: ebErr } = await runCommand(FFMPEG_BIN, [
    "-i",
    mp4Path,
    "-af",
    "ebur128=peak=true",
    "-f",
    "null",
    "-",
  ]);
  const summaryIdx = ebErr.lastIndexOf("Summary:");
  const summaryBlock = summaryIdx >= 0 ? ebErr.slice(summaryIdx) : ebErr;
  const iMatch = summaryBlock.match(/I:\s*([-\d.]+)\s*LUFS/);
  const tpMatch = summaryBlock.match(/Peak:\s*([-\d.]+)\s*dBFS/);

  const { stderr: silErr } = await runCommand(FFMPEG_BIN, [
    "-i",
    mp4Path,
    "-af",
    "silencedetect=noise=-42dB:d=0.35",
    "-f",
    "null",
    "-",
  ]);
  let silenceSec = 0;
  for (const m of silErr.matchAll(/silence_duration:\s*([0-9.]+)/g)) {
    silenceSec += parseFloat(m[1]) || 0;
  }

  const { stdout: durOut } = await runCommand(FFPROBE_BIN, [
    "-v",
    "error",
    "-show_entries",
    "format=duration",
    "-of",
    "default=noprint_wrappers=1:nokey=1",
    mp4Path,
  ]);

  return {
    lufs: iMatch ? parseFloat(iMatch[1]) : null,
    peak: tpMatch ? parseFloat(tpMatch[1]) : null,
    silenceSec: Number(silenceSec.toFixed(3)),
    durationSec: parseFloat(durOut.trim()),
  };
}

async function runMultimodalTrailerAudit(mp4Path: string): Promise<any> {
  const auditProxy = path.join(path.dirname(mp4Path), "_audit_proxy_16x9.mp4");
  await runCommand(FFMPEG_BIN, [
    "-y",
    "-i",
    mp4Path,
    "-vf",
    "scale=960:540",
    "-c:v",
    "libx264",
    "-preset",
    "fast",
    "-crf",
    "24",
    "-c:a",
    "copy",
    auditProxy,
  ]);

  const client = getGeminiClient("v1beta");
  const uploaded = await client.files.upload({
    file: auditProxy,
    config: { mimeType: "video/mp4" },
  });

  let state = uploaded;
  for (let i = 0; i < 18 && String(state.state) !== "ACTIVE"; i++) {
    await new Promise((r) => setTimeout(r, 1500));
    state = await client.files.get({ name: uploaded.name! });
  }

  const prompt = `You are a senior gaming creative director auditing this 52-second 16:9 widescreen No-Voiceover trailer for "Carrom Clash: Club Tour".
Inspect both the music+SFX audio AND the visual editing carefully. Return ONLY valid JSON:
{
  "overallScore": number (1-10),
  "hookImpactScore": number (1-10),
  "pacingAndTransitionsScore": number (1-10),
  "titleTypographyReadabilityScore": number (1-10),
  "sfxAndMusicMixScore": number (1-10),
  "zeroVoiceoverConfirmed": boolean,
  "authenticGameplayFootageConfirmed": boolean,
  "issues": string[],
  "summary": string,
  "pass": boolean
}
Pass ONLY if overallScore >= 9, zeroVoiceoverConfirmed == true, and authenticGameplayFootageConfirmed == true.`;

  const models = ["gemini-2.5-flash", "gemini-3.8-flash", "gemini-3.1-flash-lite", "gemini-3.7-flash"];
  let lastErr: unknown;
  for (const model of models) {
    try {
      const res: any = await Promise.race([
        client.models.generateContent({
          model,
          contents: [
            {
              role: "user",
              parts: [
                { fileData: { fileUri: state.uri!, mimeType: "video/mp4" } },
                { text: prompt },
              ],
            },
          ],
          config: { responseMimeType: "application/json" },
        }),
        new Promise((_, rej) => setTimeout(() => rej(new Error(`Timeout 40s on ${model}`)), 40000)),
      ]);
      const text = res?.text || res?.candidates?.[0]?.content?.parts?.[0]?.text || "{}";
      if (fs.existsSync(auditProxy)) fs.unlinkSync(auditProxy);
      return { modelUsed: model, ...JSON.parse(text) };
    } catch (e) {
      lastErr = e;
      console.warn(`  [audit ${model}] failed: ${String((e as any)?.message ?? e).slice(0, 140)}`);
    }
  }
  if (fs.existsSync(auditProxy)) fs.unlinkSync(auditProxy);
  throw lastErr;
}

async function main(): Promise<void> {
  const requiredClips = [
    "macro_01_power_break.mp4",
    "macro_02_cut_queen_cover.mp4",
    "macro_03_trickshot_solo.mp4",
    "ui_01_lobby_modes.mp4",
    "ui_02_world_tour.mp4",
    "ui_03_armory_equal.mp4",
    "ui_04_tricks_and_passplay.mp4",
    "ui_05_social_wheel_victory.mp4",
  ];
  for (const c of requiredClips) {
    const p = path.join(PUBLIC_DIR, "clips16x9", c);
    if (!fs.existsSync(p)) throw new Error(`Missing clip: ${p}`);
  }
  const mixPath = path.join(PUBLIC_DIR, "audio", "carrom_trailer_16x9_mix.wav");
  if (!fs.existsSync(mixPath)) throw new Error(`Missing audio mix: ${mixPath}`);

  fs.mkdirSync(BUILD_DIR, { recursive: true });
  fs.mkdirSync(OUT_DIR, { recursive: true });
  const qaSub = path.join(QA_DIR, "trailer16x9");
  fs.mkdirSync(qaSub, { recursive: true });

  console.log("Bundling Remotion 16:9 trailer & thumbnail...");
  const serveUrl = await bundle({
    entryPoint: path.join(ROOT_DIR, "src", "index.ts"),
    publicDir: PUBLIC_DIR,
  });

  // 1. Render 1280x720 Thumbnail Still PNG
  const thumbOut = path.join(OUT_DIR, "CarromClash_Thumbnail_16x9.png");
  const thumbComp = await selectComposition({ serveUrl, id: "CarromThumbnail16x9", inputProps: {} });
  await renderStill({ composition: thumbComp, serveUrl, output: thumbOut });
  console.log(`Rendered Thumbnail PNG -> ${thumbOut}`);

  // 2. Render 52.0s 1920x1080 60fps Master Raw Video
  const rawMp4 = path.join(BUILD_DIR, "CarromClash_Trailer16x9_Raw.mp4");
  const trailerComp = await selectComposition({
    serveUrl,
    id: "CarromTrailer16x9",
    inputProps: { audioMixFile: "audio/carrom_trailer_16x9_mix.wav" },
  });
  await renderMedia({
    composition: trailerComp,
    serveUrl,
    codec: "h264",
    crf: 15,
    pixelFormat: "yuv420p",
    outputLocation: rawMp4,
    inputProps: { audioMixFile: "audio/carrom_trailer_16x9_mix.wav" },
    concurrency: 4,
    onProgress: ({ progress }) => {
      const pct = Math.round(progress * 100);
      if (pct % 10 === 0) process.stdout.write(`\r  Rendering 1920x1080 trailer: ${pct}%`);
    },
  });
  console.log(`\nRendered raw 1920x1080 video -> ${rawMp4}`);

  // 3. Broadcast Mastering (-14.0 LUFS, Peak <= -1.0 dBFS, Lossless video copy)
  const finalMp4 = path.join(OUT_DIR, "CarromClash_Trailer_52s_16x9_NoVO.mp4");
  const chain = [
    "highpass=f=32",
    "acompressor=threshold=-22dB:ratio=2.4:attack=5:release=90:makeup=4",
    "alimiter=limit=0.84:level=disabled:attack=2:release=40",
    "loudnorm=I=-14.0:TP=-1.5:LRA=7",
    "alimiter=limit=0.85:level=disabled:attack=2:release=40",
  ].join(",");

  await runCommand(FFMPEG_BIN, [
    "-y",
    "-i",
    rawMp4,
    "-map",
    "0:v:0",
    "-map",
    "0:a:0",
    "-c:v",
    "copy",
    "-af",
    chain,
    "-c:a",
    "aac",
    "-b:a",
    "256k",
    "-ar",
    "48000",
    "-ac",
    "2",
    "-movflags",
    "+faststart",
    finalMp4,
  ]);

  const { stdout: probeJson } = await runCommand(FFPROBE_BIN, [
    "-v",
    "error",
    "-show_entries",
    "stream=codec_name,width,height,r_frame_rate,avg_frame_rate,sample_rate,channels",
    "-show_entries",
    "format=duration,size,bit_rate",
    "-of",
    "json",
    finalMp4,
  ]);

  const audioMetrics = await measureAudio(finalMp4);
  console.log(
    `Broadcast Metrics: I=${audioMetrics.lufs} LUFS | Peak=${audioMetrics.peak} dBFS | Duration=${audioMetrics.durationSec.toFixed(2)}s | LongSilence=${audioMetrics.silenceSec}s`
  );

  // 4. Extract Beat Verification Frames across every key section
  const framesDir = path.join(qaSub, "frames_8");
  fs.mkdirSync(framesDir, { recursive: true });
  const sampleTimestamps = [1.5, 6.8, 13.5, 22.3, 27.5, 32.8, 37.2, 40.0, 42.2, 49.0];
  for (let i = 0; i < sampleTimestamps.length; i++) {
    await runCommand(FFMPEG_BIN, [
      "-y",
      "-ss",
      String(sampleTimestamps[i]),
      "-i",
      finalMp4,
      "-frames:v",
      "1",
      path.join(framesDir, `beat_${i + 1}.png`),
    ]);
  }
  const contactSheet = path.join(qaSub, "contact_sheet_8beats.png");
  await runCommand(FFMPEG_BIN, [
    "-y",
    "-i",
    path.join(framesDir, "beat_%d.png"),
    "-vf",
    "scale=480:270,tile=5x2:padding=6:margin=6:color=0x06102B",
    contactSheet,
  ]);

  // 5. Multimodal Director Review
  let directorVerdict: any = null;
  try {
    directorVerdict = await runMultimodalTrailerAudit(finalMp4);
    console.log("Multimodal Trailer Audit:", JSON.stringify(directorVerdict));
  } catch (e: any) {
    directorVerdict = { error: String(e?.message ?? e) };
    console.warn("Multimodal audit note:", directorVerdict.error);
  }

  const report = {
    finalMp4,
    thumbnailPng: thumbOut,
    contactSheet,
    ffprobe: JSON.parse(probeJson),
    audioMetrics,
    sampleTimestamps,
    directorVerdict,
  };
  const reportPath = path.join(qaSub, "qa_report_16x9.json");
  fs.writeFileSync(reportPath, JSON.stringify(report, null, 2));
  console.log(`Saved full 16:9 QA report -> ${reportPath}`);
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
