import * as fs from "node:fs";
import * as path from "node:path";
import {
  AUDIO_DIR,
  FFMPEG_BIN,
  getGeminiClient,
  getLangPaths,
  getMediaDuration,
  loadBlueprint,
  parseLangArg,
  PUBLIC_DIR,
  runCommand,
  sleep,
} from "./common.ts";

// Verified clean dry studio Indian voices from Gemini Extended Voice Library
const CANDIDATE_VOICES_BY_LANG = {
  en: ["en-in-commercial-1", "en-in-podcaster-1", "en-in-commercial-2"],
  hi: ["hi-in-podcaster-8", "hi-in-commercial-11"],
};
const CANDIDATE_MODELS = ["gemini-3.8-flash-lite-tts", "gemini-3.8-flash-tts"];

async function synthesizeVoiceover(
  client: ReturnType<typeof getGeminiClient>,
  model: string,
  voice: string,
  beats: { ttsText: string; style: string }[],
  outRawWav: string
): Promise<void> {
  const contentBlocks = beats.map((b) => ({
    type: "text",
    text: b.ttsText,
    annotations: [
      {
        type: "speech_metadata",
        style: b.style,
      },
    ],
  }));

  let lastErr: unknown;
  for (let attempt = 1; attempt <= 3; attempt++) {
    try {
      const interaction: any = await client.interactions.create({
        model,
        input: [
          {
            type: "user_input",
            content: contentBlocks,
          },
        ] as any,
        response_format: { type: "audio" } as any,
        generation_config: {
          speech_config: [{ voice }],
        } as any,
      });

      const audioData: string | undefined =
        interaction?.output_audio?.data ||
        interaction?.steps
          ?.flatMap((s: any) => s?.content ?? [])
          ?.find((c: any) => c?.type === "audio" && c?.data)?.data;

      if (!audioData) {
        throw new Error(`No audio data returned from ${model} (voice=${voice})`);
      }
      fs.writeFileSync(outRawWav, Buffer.from(audioData, "base64"));
      return;
    } catch (err: any) {
      lastErr = err;
      const msg = String(err?.message ?? err);
      console.warn(`  [${model} / ${voice}] attempt ${attempt} failed: ${msg.slice(0, 180)}`);
      if (msg.includes("limit: 0") || msg.includes("requests per day")) {
        throw err;
      }
      await sleep(2000 * attempt);
    }
  }
  throw lastErr;
}

async function cleanAndNormalizeVoiceover(rawWav: string, finalWav: string): Promise<number> {
  // Hang-proof Windows filter chain (never use areverse):
  // Trim dead pauses > 0.14s cleanly, shape mobile phone clarity (80Hz HPF, -2dB@300Hz, +2.2dB@2800Hz), compress & normalize
  const filters = [
    "silenceremove=start_periods=1:start_silence=0.03:start_threshold=-38dB:stop_periods=-1:stop_duration=0.14:stop_threshold=-38dB",
    "highpass=f=80",
    "equalizer=f=300:t=q:w=1.4:g=-2.0",
    "equalizer=f=2800:t=q:w=1.2:g=2.2",
    "acompressor=threshold=-24dB:ratio=2.8:attack=6:release=90:makeup=5",
    "alimiter=limit=0.84:level=disabled:attack=2:release=40",
    "loudnorm=I=-14.0:TP=-1.5:LRA=6",
    "afade=t=in:d=0.02",
  ].join(",");

  await runCommand(FFMPEG_BIN, [
    "-y",
    "-i",
    rawWav,
    "-af",
    filters,
    "-ar",
    "48000",
    "-ac",
    "2",
    "-c:a",
    "pcm_s16le",
    finalWav,
  ]);
  return getMediaDuration(finalWav);
}

async function main(): Promise<void> {
  const force = process.argv.includes("--force");
  const lang = parseLangArg();
  const paths = getLangPaths(lang);
  const bp = loadBlueprint(lang);
  fs.mkdirSync(AUDIO_DIR, { recursive: true });
  fs.mkdirSync(paths.qaDir, { recursive: true });

  const outWav = path.join(PUBLIC_DIR, paths.voRel);
  const rawWav = path.join(AUDIO_DIR, `_raw_voiceover_${lang}.wav`);

  if (!force && fs.existsSync(outWav) && fs.statSync(outWav).size > 100_000) {
    const dur = await getMediaDuration(outWav);
    console.log(`[SKIP] Existing ${outWav} (${dur.toFixed(2)}s). Pass --force to regenerate.`);
    return;
  }

  const client = getGeminiClient("v1beta");
  const baseStyle = bp.campaign.voiceStyle;
  const beatInputs = bp.beats.map((b, i) => ({
    ttsText: b.ttsText,
    style:
      i === 0
        ? `${baseStyle}, energetic curiosity-sparking game hook`
        : i === bp.beats.length - 1
        ? `${baseStyle}, punchy inviting final call to action`
        : baseStyle,
  }));

  let usedModel = "";
  let usedVoice = "";
  for (const voice of CANDIDATE_VOICES_BY_LANG[lang]) {
    for (const model of CANDIDATE_MODELS) {
      try {
        console.log(`Synthesizing Carrom Clash [${lang}] voiceover via ${model} (voice=${voice})...`);
        await synthesizeVoiceover(client, model, voice, beatInputs, rawWav);
        usedModel = model;
        usedVoice = voice;
        break;
      } catch (err: any) {
        console.warn(`Unavailable (${model}, ${voice}): ${String(err?.message ?? err).slice(0, 160)}`);
      }
    }
    if (usedModel) break;
  }

  if (!usedModel) {
    throw new Error("All Gemini TTS models/voices failed.");
  }

  const dur = await cleanAndNormalizeVoiceover(rawWav, outWav);
  const rawDur = await getMediaDuration(rawWav);
  fs.unlinkSync(rawWav);

  const meta = {
    lang,
    model: usedModel,
    voice: usedVoice,
    rawDurationSec: Number(rawDur.toFixed(3)),
    trimmedDurationSec: Number(dur.toFixed(3)),
    generatedAt: new Date().toISOString(),
  };
  fs.writeFileSync(paths.voMetaPath, JSON.stringify(meta, null, 2));
  console.log(`Voiceover [${lang}] ready: ${outWav} | raw=${rawDur.toFixed(2)}s -> trimmed=${dur.toFixed(2)}s (voice=${usedVoice})`);
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
