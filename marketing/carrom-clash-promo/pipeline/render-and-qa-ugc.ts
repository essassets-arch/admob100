import * as fs from "node:fs";
import * as path from "node:path";
import { bundle } from "@remotion/bundler";
import { renderMedia, selectComposition } from "@remotion/renderer";
import { BUILD_DIR, FFMPEG_BIN, FFPROBE_BIN, getGeminiClient, OUT_DIR, PUBLIC_DIR, QA_DIR, ROOT_DIR, runCommand } from "./common.ts";
import type { UgcTimelineManifest } from "./build-ugc-timeline.ts";
import type { CaptionStylePreset } from "../src/CapCutCaptions.tsx";

async function measureAudioAndStreams(mp4Path: string): Promise<{
  width: number;
  height: number;
  fps: number;
  durationSec: number;
  lufs: number | null;
  peak: number | null;
  silenceSec: number;
  silencePct: number;
}> {
  const { stdout: probeRaw } = await runCommand(FFPROBE_BIN, [
    "-v",
    "error",
    "-show_entries",
    "format=duration:stream=codec_type,width,height,r_frame_rate",
    "-of",
    "json",
    mp4Path,
  ]);
  const probe = JSON.parse(probeRaw);
  const vStream = probe.streams?.find((s: any) => s.codec_type === "video") || {};
  const [num, den] = String(vStream.r_frame_rate || "60/1").split("/").map(Number);
  const fps = den ? Number((num / den).toFixed(2)) : Number(vStream.r_frame_rate || 60);
  const durationSec = parseFloat(probe.format?.duration || "0");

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

  return {
    width: Number(vStream.width || 0),
    height: Number(vStream.height || 0),
    fps,
    durationSec: Number(durationSec.toFixed(3)),
    lufs: iMatch ? parseFloat(iMatch[1]) : null,
    peak: tpMatch ? parseFloat(tpMatch[1]) : null,
    silenceSec: Number(silenceSec.toFixed(3)),
    silencePct: durationSec > 0 ? Number(((silenceSec / durationSec) * 100).toFixed(2)) : 0,
  };
}

async function runMultimodalUgcAudit(mp4Path: string): Promise<any> {
  const auditProxy = path.join(path.dirname(mp4Path), "_ugc_audit_proxy_9x16.mp4");
  await runCommand(FFMPEG_BIN, [
    "-y",
    "-i",
    mp4Path,
    "-vf",
    "scale=720:1280:flags=lanczos",
    "-c:v",
    "libx264",
    "-preset",
    "medium",
    "-crf",
    "18",
    "-c:a",
    "aac",
    "-ar",
    "48000",
    "-b:a",
    "192k",
    auditProxy,
  ]);

  const client = getGeminiClient("v1beta");
  const uploaded = await client.files.upload({
    file: auditProxy,
    config: { mimeType: "video/mp4" },
  });

  let state = uploaded;
  for (let i = 0; i < 20 && String(state.state) !== "ACTIVE"; i++) {
    await new Promise((r) => setTimeout(r, 1500));
    state = await client.files.get({ name: uploaded.name! });
  }

  const prompt = `You are a brutal performance ad QA director auditing this 22-second 9:16 mobile marketing video for "Carrom Clash: Club Tour" (English AI Creator + Live Gameplay Hybrid Ad).
Check EVERY audio+video frame ruthlessly:
1. Talking creator lip-sync accuracy in both the Opening Hook (0-7.2s) and Returning Creator Closing CTA (16.0-18.4s), plus natural realism (no 3rd arms/extra fingers/plastic skin).
2. Continuous smooth voice flow with ZERO stutters (specifically check "Only your cut angle wins" — no "win-wins"), ZERO awkward silences, and clean SFX/music ducking.
3. Caption synchronization against spoken speech, legibility over the split-screen & gameplay scenes, zero overlaps, zero clipped text, zero Unicode emoji artifacts.
4. Reels/TikTok/Shorts safe zone clearance & zero unmasked personal PII.

Return ONLY valid JSON:
{
  "lipSyncScore": number (1-10),
  "realismScore": number (1-10),
  "voiceCleanlinessScore": number (1-10),
  "captionSyncAndReadabilityScore": number (1-10),
  "overallScore": number (1-10),
  "zeroOverlapAndSafeZonesOk": boolean,
  "noStutterOrCutGlitches": boolean,
  "issues": string[],
  "summary": string,
  "pass": boolean
}`;

  const models = ["gemini-3.8-flash", "gemini-3.7-flash", "gemini-3.6-flash", "gemini-3.1-flash-lite", "gemini-3-flash-preview"];
  let lastErr: unknown;
  for (let attempt = 0; attempt < 3; attempt++) {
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
            config: { responseMimeType: "application/json", temperature: 0 },
          }),
          new Promise((_, rej) => setTimeout(() => rej(new Error(`Timeout 50s on ${model}`)), 50000)),
        ]);
        const text = (res?.text || res?.candidates?.[0]?.content?.parts?.[0]?.text || "{}").trim();
        if (fs.existsSync(auditProxy)) fs.unlinkSync(auditProxy);
        return { modelUsed: model, ...JSON.parse(text) };
      } catch (e: any) {
        lastErr = e;
        console.warn(`Audit attempt ${attempt + 1} (${model}): ${e?.message?.slice(0, 120) || e}`);
      }
    }
    await new Promise((r) => setTimeout(r, 5000 * (attempt + 1)));
  }
  if (fs.existsSync(auditProxy)) fs.unlinkSync(auditProxy);
  throw lastErr;
}

async function main(): Promise<void> {
  const styleArg = (process.argv.find((a) => a.startsWith("--captionStyle="))?.split("=")[1] ||
    "highlight-box") as CaptionStylePreset;

  const qaSub = path.join(QA_DIR, "ugc9x16");
  const timelinePath = path.join(qaSub, "timeline.json");
  if (!fs.existsSync(timelinePath)) throw new Error(`Missing timeline: ${timelinePath}`);
  const timeline = JSON.parse(fs.readFileSync(timelinePath, "utf8")) as UgcTimelineManifest;

  const required = [
    "clips9x16/ugc_hook_talk.mp4",
    "clips9x16/ugc_cta_talk.mp4",
    "clips9x16/v_01_power_break.mp4",
    "clips9x16/v_02_cut_queen_cover.mp4",
    "clips9x16/v_03_trickshot_solo.mp4",
    "clips16x9/ui_01_lobby_modes.mp4",
    "clips16x9/ui_02_world_tour.mp4",
    "clips16x9/ui_03_armory_equal.mp4",
    timeline.audioMixFile,
  ];
  for (const rel of required) {
    const p = path.join(PUBLIC_DIR, rel);
    if (!fs.existsSync(p)) throw new Error(`Missing asset: ${p}`);
  }

  fs.mkdirSync(BUILD_DIR, { recursive: true });
  fs.mkdirSync(OUT_DIR, { recursive: true });
  fs.mkdirSync(qaSub, { recursive: true });

  console.log(`Bundling CarromMarketingAd9x16 (captionStyle=${styleArg})...`);
  const serveUrl = await bundle({
    entryPoint: path.join(ROOT_DIR, "src", "index.ts"),
    publicDir: PUBLIC_DIR,
  });

  const inputProps = {
    totalDurationSec: timeline.totalDurationSec,
    audioMixFile: timeline.audioMixFile,
    captionStyle: styleArg,
    beats: timeline.beats,
  };

  const composition = await selectComposition({
    serveUrl,
    id: "CarromMarketingAd9x16",
    inputProps,
  });

  const rawMp4 = path.join(BUILD_DIR, "CarromClash_Mobile_Marketing_Ad_9x16_Raw.mp4");
  console.log(`Rendering ${composition.durationInFrames} frames (${composition.width}x${composition.height} @ ${composition.fps}fps)...`);
  await renderMedia({
    composition,
    serveUrl,
    codec: "h264",
    crf: 17,
    pixelFormat: "yuv420p",
    audioCodec: "aac",
    audioBitrate: "192k",
    outputLocation: rawMp4,
    inputProps,
    concurrency: 6,
    overwrite: true,
  });

  const finalMp4 = path.join(OUT_DIR, "CarromClash_Mobile_Marketing_Ad_9x16.mp4");
  console.log("Mastering audio with lossless video copy + linear alimiter + loudnorm I=-14.0...");
  await runCommand(FFMPEG_BIN, [
    "-y",
    "-i",
    rawMp4,
    "-c:v",
    "copy",
    "-af",
    "alimiter=limit=0.84:level=disabled,loudnorm=I=-14.0:TP=-1.5:LRA=7",
    "-c:a",
    "aac",
    "-ar",
    "48000",
    "-b:a",
    "192k",
    "-movflags",
    "+faststart",
    finalMp4,
  ]);

  const metrics = await measureAudioAndStreams(finalMp4);
  console.log("Broadcast Master Metrics:", JSON.stringify(metrics));

  // Extract 9-frame comprehensive contact sheet covering EVERY single beat (Hooks, Split, Break, Queen, Dubai, Offline, Tricks/Victory, Creator CTA, Hero Endcard)
  const contactSheet = path.join(qaSub, "contact_sheet_9frames.png");
  const sampleTs = [1.4, 5.2, 7.65, 9.45, 11.4, 12.6, 14.55, 17.0, 20.2];
  const framePaths: string[] = [];
  for (let i = 0; i < sampleTs.length; i++) {
    const fp = path.join(qaSub, `_cs_${i}.png`);
    await runCommand(FFMPEG_BIN, [
      "-y",
      "-ss",
      String(sampleTs[i]),
      "-i",
      finalMp4,
      "-frames:v",
      "1",
      "-vf",
      "scale=360:640:flags=lanczos",
      fp,
    ]);
    framePaths.push(fp);
  }
  const tileArgs: string[] = ["-y"];
  for (const fp of framePaths) tileArgs.push("-i", fp);
  tileArgs.push(
    "-filter_complex",
    "[0:v][1:v][2:v]hstack=inputs=3[r1];[3:v][4:v][5:v]hstack=inputs=3[r2];[6:v][7:v][8:v]hstack=inputs=3[r3];[r1][r2][r3]vstack=inputs=3[out]",
    "-map",
    "[out]",
    contactSheet
  );
  await runCommand(FFMPEG_BIN, tileArgs);
  for (const fp of framePaths) {
    if (fs.existsSync(fp)) fs.unlinkSync(fp);
  }
  console.log(`Extracted 9-frame Contact Sheet -> ${contactSheet}`);

  let audit: any = null;
  try {
    audit = await runMultimodalUgcAudit(finalMp4);
  } catch (e: any) {
    audit = { error: String(e?.message || e), pass: false };
  }
  const reportPath = path.join(qaSub, "qa_report.json");
  fs.writeFileSync(reportPath, JSON.stringify({ captionStyle: styleArg, metrics, audit }, null, 2));
  console.log(`QA Report -> ${reportPath}`);
  console.log(JSON.stringify(audit, null, 2));
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
