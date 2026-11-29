import fs from "node:fs";
import path from "node:path";

const unityRoot = "d:\\projects\\admob100\\unity\\games\\game_021_carrom_clash";
const resMemesDir = path.join(unityRoot, "Assets", "Resources", "Audio", "Memes");
const streamMemesDir = path.join(unityRoot, "Assets", "StreamingAssets", "Audio", "Memes");
const resAudioDir = path.join(unityRoot, "Assets", "Resources", "Audio");

fs.mkdirSync(resMemesDir, { recursive: true });
fs.mkdirSync(streamMemesDir, { recursive: true });
fs.mkdirSync(resAudioDir, { recursive: true });

const voiceMemes = [
  {
    id: "meme_rani_to_pappa_ni",
    title: "Rani to Pappa ni!",
    lang: "gu",
    text: "રાણી તો પપ્પાની!",
  },
  {
    id: "meme_wah_ustad",
    title: "Wah Ustad!",
    lang: "hi",
    text: "वाह उस्ताद! क्या कट मारा!",
  },
  {
    id: "meme_striker_gayo",
    title: "Striker Gayo!",
    lang: "gu",
    text: "અરે ભાઈ! સ્ટ્રાઈકર ગયો!",
  },
  {
    id: "meme_jordaar_shot",
    title: "Jordaar Shot!",
    lang: "gu",
    text: "જોરદાર શોટ બોસ!",
  },
  {
    id: "meme_chai_lao",
    title: "Chai Lao!",
    lang: "hi",
    text: "चाय लाओ, बोर्ड साफ है!",
  },
  {
    id: "meme_cover_pakku",
    title: "Cover Pakku!",
    lang: "gu",
    text: "રાણી કવર પાક્કું છે!",
  },
];

async function fetchSpokenMp3(lang, text) {
  const url = `https://translate.google.com/translate_tts?ie=UTF-8&tl=${encodeURIComponent(lang)}&client=tw-ob&q=${encodeURIComponent(text)}`;
  const res = await fetch(url, {
    headers: {
      "User-Agent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36",
      Referer: "https://translate.google.com/",
    },
  });
  if (!res.ok) {
    throw new Error(`TTS HTTP ${res.status} for ${lang}: ${text}`);
  }
  const buf = Buffer.from(await res.arrayBuffer());
  if (buf.length < 1000) {
    throw new Error(`TTS returned too few bytes (${buf.length}) for ${text}`);
  }
  return buf;
}

function writeMonoWav(filePath, samples, sampleRate = 44100) {
  const numSamples = samples.length;
  const dataBytes = numSamples * 2;
  const buf = Buffer.alloc(44 + dataBytes);
  buf.write("RIFF", 0);
  buf.writeUInt32LE(36 + dataBytes, 4);
  buf.write("WAVE", 8);
  buf.write("fmt ", 12);
  buf.writeUInt32LE(16, 16);
  buf.writeUInt16LE(1, 20);
  buf.writeUInt16LE(1, 22);
  buf.writeUInt32LE(sampleRate, 24);
  buf.writeUInt32LE(sampleRate * 2, 28);
  buf.writeUInt16LE(2, 32);
  buf.writeUInt16LE(16, 34);
  buf.write("data", 36);
  buf.writeUInt32LE(dataBytes, 40);
  for (let i = 0; i < numSamples; i++) {
    const clamped = Math.max(-1, Math.min(1, samples[i]));
    buf.writeInt16LE(Math.round(clamped * 32767), 44 + i * 2);
  }
  fs.writeFileSync(filePath, buf);
}

// 1. Crisp wooden/brass pin clack for Physical 8-Wedge Lucky Wheel (55ms)
function generateWheelTickWav() {
  const sr = 44100;
  const len = Math.floor(sr * 0.065);
  const out = new Float32Array(len);
  let seed = 4242;
  for (let i = 0; i < len; i++) {
    const t = i / sr;
    seed = (seed * 1664525 + 1013904223) >>> 0;
    const n = ((seed & 0xffff) / 32768) - 1;
    const attack = Math.min(1, t / 0.0012);
    const body = Math.sin(2 * Math.PI * 1480 * t) * Math.exp(-t * 95) * 0.52;
    const wood = Math.sin(2 * Math.PI * 690 * t) * Math.exp(-t * 68) * 0.42;
    const brass = Math.sin(2 * Math.PI * 3120 * t) * Math.exp(-t * 140) * 0.25;
    const click = n * Math.exp(-t * 240) * 0.35;
    out[i] = Math.tanh((body + wood + brass + click) * attack * 1.35) * 0.92;
  }
  writeMonoWav(path.join(resAudioDir, "sfx_wheel_tick.wav"), out, sr);
}

// 2. Bright Royal-Match style metallic gold coin-fly clink (210ms)
function generateCoinFlyClinkWav() {
  const sr = 44100;
  const len = Math.floor(sr * 0.22);
  const out = new Float32Array(len);
  for (let i = 0; i < len; i++) {
    const t = i / sr;
    const attack = Math.min(1, t / 0.002);
    const p1 = Math.sin(2 * Math.PI * 2637 * t) * Math.exp(-t * 18) * 0.45; // E7
    const p2 = Math.sin(2 * Math.PI * 3520 * t) * Math.exp(-t * 24) * 0.32; // A7 shimmer
    const p3 = Math.sin(2 * Math.PI * 5274 * t) * Math.exp(-t * 36) * 0.16; // E8 sparkle
    out[i] = Math.tanh((p1 + p2 + p3) * attack * 1.15) * 0.88;
  }
  writeMonoWav(path.join(resAudioDir, "sfx_coin_fly_clink.wav"), out, sr);
}

async function main() {
  for (const m of voiceMemes) {
    const mp3 = await fetchSpokenMp3(m.lang, m.text);
    const resPath = path.join(resMemesDir, `${m.id}.mp3`);
    const streamPath = path.join(streamMemesDir, `${m.id}.mp3`);
    fs.writeFileSync(resPath, mp3);
    fs.writeFileSync(streamPath, mp3);
    console.log(`VOICE_OK: ${m.id}.mp3 (${m.lang}, ${mp3.length} bytes) -> "${m.title}"`);
  }
  generateWheelTickWav();
  generateCoinFlyClinkWav();
  console.log("FOLEY_OK: sfx_wheel_tick.wav + sfx_coin_fly_clink.wav");
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
