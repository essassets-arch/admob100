/**
 * Synthesizes 9 crisp, warm, studio-grade Kyoto acoustic/foley .wav SFX
 * (16-bit PCM, 22050 Hz mono, total < 120 KB) for 100% offline native playback.
 */
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const OUT_DIR = path.resolve(__dirname, "../assets/sfx");
fs.mkdirSync(OUT_DIR, { recursive: true });

const SAMPLE_RATE = 22050;

function writeWav(filename, samples) {
  const numSamples = samples.length;
  const buffer = Buffer.alloc(44 + numSamples * 2);
  buffer.write("RIFF", 0);
  buffer.writeUInt32LE(36 + numSamples * 2, 4);
  buffer.write("WAVE", 8);
  buffer.write("fmt ", 12);
  buffer.writeUInt32LE(16, 16); // PCM chunk size
  buffer.writeUInt16LE(1, 20); // PCM format
  buffer.writeUInt16LE(1, 22); // mono
  buffer.writeUInt32LE(SAMPLE_RATE, 24);
  buffer.writeUInt32LE(SAMPLE_RATE * 2, 28); // byte rate
  buffer.writeUInt16LE(2, 32); // block align
  buffer.writeUInt16LE(16, 34); // bits per sample
  buffer.write("data", 36);
  buffer.writeUInt32LE(numSamples * 2, 40);

  for (let i = 0; i < numSamples; i++) {
    const clamped = Math.max(-1, Math.min(1, samples[i]));
    buffer.writeInt16LE(Math.round(clamped * 32767), 44 + i * 2);
  }
  const dest = path.join(OUT_DIR, filename);
  fs.writeFileSync(dest, buffer);
  return buffer.length;
}

function makeBuffer(durationSec) {
  return new Float32Array(Math.floor(SAMPLE_RATE * durationSec));
}

// Deterministic PRNG for warm organic brush/wood transients
function makeNoise(seed = 1337) {
  let s = seed >>> 0;
  return () => {
    s = (Math.imul(1664525, s) + 1013904223) >>> 0;
    return (s / 0xffffffff) * 2 - 1;
  };
}

function addPluck(buf, startSec, freq, durationSec, gain = 0.45, harmonicMix = 0.35) {
  const startIdx = Math.floor(startSec * SAMPLE_RATE);
  const len = Math.floor(durationSec * SAMPLE_RATE);
  for (let i = 0; i < len && startIdx + i < buf.length; i++) {
    const t = i / SAMPLE_RATE;
    const attack = Math.min(1, t / 0.004);
    const decay = Math.exp(-t / (durationSec * 0.32));
    const overtoneDecay = Math.exp(-t / (durationSec * 0.14));
    const wave =
      Math.sin(2 * Math.PI * freq * t) +
      harmonicMix * Math.sin(2 * Math.PI * freq * 2 * t) * overtoneDecay +
      harmonicMix * 0.45 * Math.sin(2 * Math.PI * freq * 3 * t) * overtoneDecay;
    buf[startIdx + i] += wave * attack * decay * gain;
  }
}

function addWoodHit(buf, startSec, fStart, fEnd, durationSec, gain = 0.55, noiseGain = 0.15) {
  const startIdx = Math.floor(startSec * SAMPLE_RATE);
  const len = Math.floor(durationSec * SAMPLE_RATE);
  const rand = makeNoise(Math.round(fStart * 17));
  let phase = 0;
  for (let i = 0; i < len && startIdx + i < buf.length; i++) {
    const t = i / SAMPLE_RATE;
    const progress = t / durationSec;
    const freq = fStart + (fEnd - fStart) * Math.pow(progress, 0.55);
    phase += (2 * Math.PI * freq) / SAMPLE_RATE;
    const env = Math.min(1, t / 0.002) * Math.exp(-t / (durationSec * 0.24));
    const clickEnv = Math.exp(-t / 0.007);
    const body = Math.sin(phase) + 0.32 * Math.sin(phase * 2.42) * Math.exp(-t / 0.015);
    buf[startIdx + i] += (body * env + rand() * noiseGain * clickEnv) * gain;
  }
}

// 1. Ink Fill: crisp warm wooden stamp "tok"
const fill = makeBuffer(0.085);
addWoodHit(fill, 0, 390, 205, 0.08, 0.65, 0.18);
addPluck(fill, 0, 520, 0.055, 0.18, 0.2);

// 2. Cross Mark: crisp bamboo pick "tick"
const cross = makeBuffer(0.065);
addWoodHit(cross, 0, 1280, 840, 0.058, 0.52, 0.22);

// 3. Erase: soft paper brush lift
const erase = makeBuffer(0.075);
{
  const rand = makeNoise(901);
  let lp = 0;
  for (let i = 0; i < erase.length; i++) {
    const t = i / SAMPLE_RATE;
    const env = Math.sin(Math.PI * Math.min(1, t / 0.072)) * Math.exp(-t / 0.035);
    lp = lp * 0.72 + rand() * 0.28;
    erase[i] = lp * env * 0.42 + Math.sin(2 * Math.PI * (300 - t * 1400) * t) * env * 0.16;
  }
}

// 4. Mistake: warm low damped taiko thud (non-jarring minor interval)
const mistake = makeBuffer(0.26);
addWoodHit(mistake, 0, 168, 92, 0.22, 0.65, 0.12);
addWoodHit(mistake, 0.055, 146, 82, 0.19, 0.48, 0.08);

// 5. Row/Column Completed: Kyoto pentatonic koto two-note chime (D5 -> A5)
const lineComplete = makeBuffer(0.42);
addPluck(lineComplete, 0.0, 587.33, 0.32, 0.44, 0.4);
addPluck(lineComplete, 0.075, 880.0, 0.34, 0.48, 0.45);

// 6. Hint Revealed: shimmering temple bell chime (A5 + E6)
const hint = makeBuffer(0.45);
addPluck(hint, 0.0, 880.0, 0.36, 0.36, 0.5);
addPluck(hint, 0.05, 1318.51, 0.38, 0.38, 0.35);

// 7. Undo: reverse woody double-flick
const undo = makeBuffer(0.12);
addWoodHit(undo, 0.0, 540, 380, 0.055, 0.42, 0.14);
addWoodHit(undo, 0.045, 390, 260, 0.065, 0.38, 0.12);

// 8. Victory Fanfare: Kyoto Yo-scale pentatonic koto arpeggio (D5 -> E5 -> G5 -> A5 -> D6)
const victory = makeBuffer(1.25);
const notes = [
  [0.0, 587.33, 0.65, 0.38],
  [0.085, 659.25, 0.65, 0.38],
  [0.17, 783.99, 0.7, 0.4],
  [0.255, 880.0, 0.8, 0.42],
  [0.36, 1174.66, 0.88, 0.48],
  [0.36, 587.33, 0.88, 0.25], // warm octave base
  [0.36, 880.0, 0.85, 0.22] // fifth resonance
];
for (const [start, freq, dur, gain] of notes) {
  addPluck(victory, start, freq, dur, gain, 0.42);
}

// 9. UI Tap: crisp subtle woodblock click
const tap = makeBuffer(0.042);
addWoodHit(tap, 0, 720, 480, 0.038, 0.38, 0.16);

const files = [
  ["fill.wav", fill],
  ["cross.wav", cross],
  ["erase.wav", erase],
  ["mistake.wav", mistake],
  ["line_complete.wav", lineComplete],
  ["hint.wav", hint],
  ["undo.wav", undo],
  ["victory.wav", victory],
  ["tap.wav", tap]
];

let totalBytes = 0;
for (const [name, samples] of files) {
  totalBytes += writeWav(name, samples);
}
console.log(`[gen-sfx] Generated ${files.length} Kyoto acoustic SFX WAV files in ${OUT_DIR} (${(totalBytes / 1024).toFixed(1)} KB total)`);
