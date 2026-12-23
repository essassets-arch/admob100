import * as fs from "node:fs";
import * as path from "node:path";
import { getGeminiClient, QA_DIR, ROOT_DIR } from "./common.ts";

function analyzeWavEnvelope(wavPath: string, windowMs = 25): Array<{ t: number; rmsDb: number; peakDb: number }> {
  const buf = fs.readFileSync(wavPath);
  // Find "data" chunk offset cleanly
  let offset = 12;
  let dataStart = 44;
  let dataSize = buf.length - 44;
  let sampleRate = 48000;
  let channels = 2;
  while (offset + 8 < buf.length) {
    const id = buf.toString("ascii", offset, offset + 4);
    const sz = buf.readUInt32LE(offset + 4);
    if (id === "fmt ") {
      channels = buf.readUInt16LE(offset + 10);
      sampleRate = buf.readUInt32LE(offset + 12);
    } else if (id === "data") {
      dataStart = offset + 8;
      dataSize = sz;
      break;
    }
    offset += 8 + sz;
  }

  const bytesPerFrame = channels * 2;
  const framesPerWindow = Math.max(1, Math.round((sampleRate * windowMs) / 1000));
  const totalFrames = Math.floor(Math.min(dataSize, buf.length - dataStart) / bytesPerFrame);
  const out: Array<{ t: number; rmsDb: number; peakDb: number }> = [];

  for (let f = 0; f < totalFrames; f += framesPerWindow) {
    const endF = Math.min(totalFrames, f + framesPerWindow);
    let sumSq = 0;
    let maxAbs = 0;
    const count = (endF - f) * channels;
    for (let i = f; i < endF; i++) {
      for (let ch = 0; ch < channels; ch++) {
        const s = buf.readInt16LE(dataStart + i * bytesPerFrame + ch * 2) / 32768;
        const abs = Math.abs(s);
        if (abs > maxAbs) maxAbs = abs;
        sumSq += s * s;
      }
    }
    const rms = Math.sqrt(sumSq / Math.max(1, count));
    const rmsDb = rms > 1e-6 ? 20 * Math.log10(rms) : -96;
    const peakDb = maxAbs > 1e-6 ? 20 * Math.log10(maxAbs) : -96;
    out.push({
      t: Number((f / sampleRate).toFixed(3)),
      rmsDb: Number(rmsDb.toFixed(1)),
      peakDb: Number(peakDb.toFixed(1)),
    });
  }
  return out;
}

async function main(): Promise<void> {
  const wavPath = path.join(ROOT_DIR, "raw_ai", "creator_ext_48k.wav");
  const wav16kPath = path.join(ROOT_DIR, "raw_ai", "creator_ext_16k.wav");
  const outDir = path.join(QA_DIR, "ugc9x16");
  fs.mkdirSync(outDir, { recursive: true });

  const env = analyzeWavEnvelope(wavPath, 25);
  fs.writeFileSync(path.join(outDir, "pcm_envelope_25ms.json"), JSON.stringify(env, null, 2));

  console.log("--- 0.00s - 8.10s (Base) valleys & speech ---");
  for (const e of env.filter((x) => x.t <= 8.1)) {
    if (e.t >= 7.0 || e.t <= 0.45) {
      const bar = "#".repeat(Math.max(0, Math.round((e.rmsDb + 55) / 2)));
      console.log(`${e.t.toFixed(3)}s | rms=${String(e.rmsDb).padStart(5)} | pk=${String(e.peakDb).padStart(5)} | ${bar}`);
    }
  }

  console.log("--- 8.00s - 10.25s ('Only your cut angle win wins.') ---");
  for (const e of env.filter((x) => x.t >= 8.0 && x.t <= 10.25)) {
    const bar = "#".repeat(Math.max(0, Math.round((e.rmsDb + 55) / 2)));
    console.log(`${e.t.toFixed(3)}s | rms=${String(e.rmsDb).padStart(5)} | pk=${String(e.peakDb).padStart(5)} | ${bar}`);
  }

  console.log("--- 13.40s - 15.50s (Extend 1 -> Extend 2 gap) ---");
  for (const e of env.filter((x) => x.t >= 13.4 && x.t <= 15.5)) {
    const bar = "#".repeat(Math.max(0, Math.round((e.rmsDb + 55) / 2)));
    console.log(`${e.t.toFixed(3)}s | rms=${String(e.rmsDb).padStart(5)} | pk=${String(e.peakDb).padStart(5)} | ${bar}`);
  }

  console.log("--- 18.60s - 22.04s ('download Carrom Clash free today.') ---");
  for (const e of env.filter((x) => x.t >= 18.6 && x.t <= 22.04)) {
    const bar = "#".repeat(Math.max(0, Math.round((e.rmsDb + 55) / 2)));
    console.log(`${e.t.toFixed(3)}s | rms=${String(e.rmsDb).padStart(5)} | pk=${String(e.peakDb).padStart(5)} | ${bar}`);
  }

  // Try quick 15s-timeout word timestamp check on Gemini
  const audioB64 = fs.readFileSync(wav16kPath).toString("base64");
  const client = getGeminiClient("v1beta");
  for (const model of ["gemini-3.5-flash", "gemini-flash-lite-latest", "gemini-3.1-flash-lite"]) {
    try {
      const resp: any = await Promise.race([
        client.models.generateContent({
          model,
          contents: [
            {
              role: "user",
              parts: [
                { inlineData: { mimeType: "audio/wav", data: audioB64 } },
                {
                  text: `Give exact timestamps (startSec, endSec to 2 decimals) for every spoken word and any stutter like "win-" before "wins" in this WAV. Return JSON: {"words":[{"word":string,"startSec":number,"endSec":number}]}`,
                },
              ],
            },
          ],
          config: { responseMimeType: "application/json", temperature: 0 },
        }),
        new Promise((_, rej) => setTimeout(() => rej(new Error("timeout 15s")), 15000)),
      ]);
      const parsed = JSON.parse((resp?.text || "{}").trim());
      if (parsed?.words?.length) {
        fs.writeFileSync(path.join(outDir, "raw_words_audit.json"), JSON.stringify({ model, ...parsed }, null, 2));
        console.log(`=== WORDS VIA ${model} (${parsed.words.length}) ===`);
        for (const w of parsed.words) {
          console.log(`${Number(w.startSec).toFixed(2)} - ${Number(w.endSec).toFixed(2)} : ${w.word}`);
        }
        break;
      }
    } catch (e: any) {
      console.warn(`SKIP ${model}: ${e?.message?.slice(0, 110) || e}`);
    }
  }
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
