import * as fs from "node:fs";
import * as path from "node:path";
import {
  FFMPEG_BIN,
  FFPROBE_BIN,
  getGeminiClient,
  getLangPaths,
  OUT_DIR,
  parseLangArg,
  runCommand,
  TimelineManifest,
} from "./common.ts";

async function measureLoudnessAndSilence(mp4Path: string): Promise<{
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
    "silencedetect=noise=-42dB:d=0.14",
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

async function runMultimodalVideoAudit(mp4Path: string, manifest: TimelineManifest): Promise<any> {
  // Compress light audit proxy (540x960) so Gemini multimodal upload+review finishes in <15s
  const auditProxyMp4 = path.join(path.dirname(mp4Path), `_audit_proxy_${manifest.lang || "en"}.mp4`);
  await runCommand(FFMPEG_BIN, [
    "-y",
    "-i",
    mp4Path,
    "-vf",
    "scale=540:960",
    "-c:v",
    "libx264",
    "-preset",
    "fast",
    "-crf",
    "24",
    "-c:a",
    "copy",
    auditProxyMp4,
  ]);
  const client = getGeminiClient("v1beta");
  const uploaded = await client.files.upload({
    file: auditProxyMp4,
    config: { mimeType: "video/mp4" },
  });

  // Poll until active
  let fileState = uploaded;
  for (let i = 0; i < 15 && String(fileState.state) !== "ACTIVE"; i++) {
    await new Promise((r) => setTimeout(r, 1500));
    fileState = await client.files.get({ name: uploaded.name! });
  }

  const prompt = `You are a ruthless Performance Ad & Mobile Game Trailer Director auditing this ${manifest.totalDurationSec.toFixed(1)}s vertical 9:16 video for "${manifest.brandName}".
Inspect both the audio track AND video frames critically. Return ONLY valid JSON with:
{
  "overallScore": number (1-10),
  "voiceCleanlinessScore": number (1-10),
  "captionsAccuracyScore": number (1-10),
  "editingPaceScore": number (1-10),
  "safeZoneClearanceOk": boolean,
  "audioSyncedWithGameplay": boolean,
  "zeroJargonOrGlitches": boolean,
  "summary": string,
  "issues": string[],
  "pass": boolean
}
Pass ONLY if voiceCleanlinessScore >= 9, captionsAccuracyScore >= 9, editingPaceScore >= 9, safeZoneClearanceOk == true, and overallScore >= 9.`;

  const models = ["gemini-3.8-flash", "gemini-3.7-flash", "gemini-3.1-flash-lite", "gemini-2.5-pro"];
  let lastErr: unknown;
  for (const model of models) {
    try {
      const controller = new AbortController();
      const timer = setTimeout(() => controller.abort(), 35000);
      const res: any = await Promise.race([
        client.models.generateContent({
          model,
          contents: [
            {
              role: "user",
              parts: [
                { fileData: { fileUri: fileState.uri!, mimeType: "video/mp4" } },
                { text: prompt },
              ],
            },
          ],
          config: {
            responseMimeType: "application/json",
          },
        }),
        new Promise((_, reject) =>
          setTimeout(() => reject(new Error(`Timeout 35s on ${model}`)), 35000)
        ),
      ]);
      clearTimeout(timer);
      const text = res?.text || res?.candidates?.[0]?.content?.parts?.[0]?.text || "{}";
      if (fs.existsSync(auditProxyMp4)) fs.unlinkSync(auditProxyMp4);
      return { modelUsed: model, ...JSON.parse(text) };
    } catch (err) {
      lastErr = err;
      console.warn(`  [audit ${model}] failed: ${String((err as any)?.message ?? err).slice(0, 140)}`);
    }
  }
  if (fs.existsSync(auditProxyMp4)) fs.unlinkSync(auditProxyMp4);
  throw lastErr;
}

async function main(): Promise<void> {
  const lang = parseLangArg();
  const paths = getLangPaths(lang);
  const rawRender = paths.rawRenderMp4;
  if (!fs.existsSync(rawRender)) {
    throw new Error(`Missing raw render: ${rawRender}`);
  }
  const manifest = JSON.parse(fs.readFileSync(paths.timelinePath, "utf8")) as TimelineManifest;
  fs.mkdirSync(OUT_DIR, { recursive: true });
  fs.mkdirSync(paths.qaDir, { recursive: true });

  const finalMp4 = paths.finalMp4;

  // Lossless Video Copy + Broadcast Linear Limiter (-14.0 LUFS, Peak <= -1.0 dBFS)
  const audioChain = [
    "highpass=f=80",
    "equalizer=f=300:t=q:w=1.4:g=-2.0",
    "equalizer=f=2800:t=q:w=1.2:g=2.2",
    "acompressor=threshold=-26dB:ratio=3.0:attack=4:release=85:makeup=6",
    "alimiter=limit=0.84:level=disabled:attack=2:release=40",
    "loudnorm=I=-14.0:TP=-1.5:LRA=7",
    "alimiter=limit=0.85:level=disabled:attack=2:release=40",
  ].join(",");

  await runCommand(FFMPEG_BIN, [
    "-y",
    "-i",
    rawRender,
    "-map",
    "0:v:0",
    "-map",
    "0:a:0",
    "-c:v",
    "copy",
    "-af",
    audioChain,
    "-c:a",
    "aac",
    "-b:a",
    "192k",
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
    "stream=codec_name,width,height,r_frame_rate,avg_frame_rate",
    "-show_entries",
    "format=duration,size",
    "-of",
    "json",
    finalMp4,
  ]);

  const audioMetrics = await measureLoudnessAndSilence(finalMp4);
  console.log(`Loudness Summary: I=${audioMetrics.lufs} LUFS | Peak=${audioMetrics.peak} dBFS | Silence=${audioMetrics.silenceSec}s / ${audioMetrics.durationSec.toFixed(2)}s`);

  if (audioMetrics.lufs === null || audioMetrics.lufs < -15.5 || audioMetrics.lufs > -12.5) {
    throw new Error(`LUFS out of broadcast bounds [-15.5, -12.5]: ${audioMetrics.lufs}`);
  }
  if (audioMetrics.peak === null || audioMetrics.peak > -1.0) {
    throw new Error(`Audio Peak exceeds -1.0 dBFS clipping limit: ${audioMetrics.peak}`);
  }

  // Extract 8-Frame Contact Sheet across 0.3s .. duration-0.3s for Visual QA
  const framesDir = path.join(paths.qaDir, "frames_8");
  fs.mkdirSync(framesDir, { recursive: true });
  const contactSheet = paths.contactSheetPng;
  const sampleTs = Array.from({ length: 8 }, (_, idx) =>
    Number((0.35 + ((audioMetrics.durationSec - 0.7) * idx) / 7).toFixed(2))
  );
  for (let i = 0; i < sampleTs.length; i++) {
    await runCommand(FFMPEG_BIN, [
      "-y",
      "-ss",
      String(sampleTs[i]),
      "-i",
      finalMp4,
      "-frames:v",
      "1",
      path.join(framesDir, `frame_${i + 1}.png`),
    ]);
  }
  await runCommand(FFMPEG_BIN, [
    "-y",
    "-i",
    path.join(framesDir, "frame_%d.png"),
    "-vf",
    "scale=270:480,tile=4x2",
    contactSheet,
  ]);

  let multimodalVerdict: any = null;
  try {
    multimodalVerdict = await runMultimodalVideoAudit(finalMp4, manifest);
    console.log("Multimodal Gemini Audit Verdict:", JSON.stringify(multimodalVerdict));
  } catch (err: any) {
    console.warn("Multimodal audit note:", String(err?.message ?? err).slice(0, 180));
    multimodalVerdict = { error: String(err?.message ?? err) };
  }

  const report = {
    lang,
    finalMp4,
    srtFile: paths.finalSrt,
    contactSheet,
    ffprobe: JSON.parse(probeJson),
    audioMetrics,
    sampleTimestampsSec: sampleTs,
    multimodalVerdict,
  };
  fs.writeFileSync(paths.qaReportJson, JSON.stringify(report, null, 2));
  console.log(`Saved full QA report [${lang}] -> ${paths.qaReportJson}`);
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
