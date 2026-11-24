/**
 * Synthesizes 9 broadcast cinema hardware & director monitor .wav SFX
 * (16-bit PCM, 22050 Hz mono, < 100 KB total) for 100% offline native playback.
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
  buffer.writeUInt32LE(16, 16);
  buffer.writeUInt16LE(1, 20);
  buffer.writeUInt16LE(1, 22);
  buffer.writeUInt32LE(SAMPLE_RATE, 24);
  buffer.writeUInt32LE(SAMPLE_RATE * 2, 28);
  buffer.writeUInt16LE(2, 32);
  buffer.writeUInt16LE(16, 34);
  buffer.write("data", 36);
  buffer.writeUInt32LE(numSamples * 2, 40);

  for (let i = 0; i < numSamples; i++) {
    const clamped = Math.max(-1, Math.min(1, samples[i]));
    buffer.writeInt16LE(Math.round(clamped * 32767), 44 + i * 2);
  }
  fs.writeFileSync(path.join(OUT_DIR, filename), buffer);
  return buffer.length;
}

function makeBuf(sec) {
  return new Float32Array(Math.floor(SAMPLE_RATE * sec));
}

function makeNoise(seed = 4201) {
  let s = seed >>> 0;
  return () => {
    s = (Math.imul(1664525, s) + 1013904223) >>> 0;
    return (s / 0xffffffff) * 2 - 1;
  };
}

function addTone(buf, startSec, freq, dur, gain = 0.45, harmonic = 0.15) {
  const sIdx = Math.floor(startSec * SAMPLE_RATE);
  const len = Math.floor(dur * SAMPLE_RATE);
  for (let i = 0; i < len && sIdx + i < buf.length; i++) {
    const t = i / SAMPLE_RATE;
    const attack = Math.min(1, t / 0.004);
    const release = Math.min(1, (dur - t) / 0.018);
    const env = attack * Math.max(0, release) * Math.exp(-t / (dur * 0.65));
    const sig =
      Math.sin(2 * Math.PI * freq * t) +
      harmonic * Math.sin(2 * Math.PI * freq * 2 * t) * Math.exp(-t / 0.06);
    buf[sIdx + i] += sig * env * gain;
  }
}

function addMechSwitch(buf, startSec, fHigh, fLow, dur, gain = 0.55, seed = 101) {
  const sIdx = Math.floor(startSec * SAMPLE_RATE);
  const len = Math.floor(dur * SAMPLE_RATE);
  const rand = makeNoise(seed);
  let phase = 0;
  for (let i = 0; i < len && sIdx + i < buf.length; i++) {
    const t = i / SAMPLE_RATE;
    const freq = fHigh + (fLow - fHigh) * Math.pow(t / dur, 0.45);
    phase += (2 * Math.PI * freq) / SAMPLE_RATE;
    const env = Math.min(1, t / 0.0015) * Math.exp(-t / (dur * 0.22));
    const click = rand() * Math.exp(-t / 0.006) * 0.35;
    buf[sIdx + i] += (Math.sin(phase) * env + click) * gain;
  }
}

// 1. SMPTE 1000 Hz Countdown Pip (3... 2... 1...)
const countdownTick = makeBuf(0.11);
addTone(countdownTick, 0, 1000, 0.095, 0.46, 0.06);

// 2. Broadcast "ACTION / ROLLING" Go Chime (1500 Hz crisp two-tone)
const countdownGo = makeBuf(0.24);
addTone(countdownGo, 0.0, 1000, 0.08, 0.32, 0.1);
addTone(countdownGo, 0.055, 1500, 0.175, 0.48, 0.15);

// 3. Director Cue Marker Bell (gentle high glass cue)
const cueMarker = makeBuf(0.28);
addTone(cueMarker, 0.0, 1174.66, 0.24, 0.34, 0.35);
addTone(cueMarker, 0.04, 1760.0, 0.22, 0.24, 0.2);

// 4. Heavy Cinema Transport Detent Click (Play / Pause / Rewind)
const transportClick = makeBuf(0.065);
addMechSwitch(transportClick, 0.0, 820, 260, 0.052, 0.62, 707);

// 5. Mechanical Beam-Splitter Mirror Flip Clack
const mirrorFlip = makeBuf(0.13);
addMechSwitch(mirrorFlip, 0.0, 1450, 620, 0.042, 0.48, 303);
addMechSwitch(mirrorFlip, 0.048, 680, 240, 0.072, 0.56, 309);

// 6. Cinema Clapboard Slate Snap ("CLACK!" — Take Saved / Script Saved)
const takeSaved = makeBuf(0.18);
{
  const rand = makeNoise(888);
  let hp = 0;
  let prev = 0;
  for (let i = 0; i < takeSaved.length; i++) {
    const t = i / SAMPLE_RATE;
    const raw = rand();
    hp = raw - prev * 0.65;
    prev = raw;
    const snapEnv = Math.exp(-t / 0.016);
    const woodRes =
      (Math.sin(2 * Math.PI * 520 * t) + 0.5 * Math.sin(2 * Math.PI * 1180 * t)) *
      Math.exp(-t / 0.032);
    takeSaved[i] = (hp * snapEnv * 0.72 + woodRes * 0.42) * 0.82;
  }
  addTone(takeSaved, 0.05, 880, 0.12, 0.16, 0.2);
}

// 7. Rotary Encoder Jog-Wheel Detent Tick (WPM / Font Speed)
const speedTick = makeBuf(0.032);
addMechSwitch(speedTick, 0.0, 1650, 1050, 0.026, 0.4, 511);

// 8. Subtle Anodized UI Tap
const tap = makeBuf(0.038);
addMechSwitch(tap, 0.0, 960, 520, 0.032, 0.36, 912);

// 9. Soft Studio Warning Buzz
const error = makeBuf(0.2);
addTone(error, 0.0, 220, 0.085, 0.4, 0.45);
addTone(error, 0.095, 185, 0.095, 0.42, 0.45);

const all = [
  ["countdown_tick.wav", countdownTick],
  ["countdown_go.wav", countdownGo],
  ["cue_marker.wav", cueMarker],
  ["transport_click.wav", transportClick],
  ["mirror_flip.wav", mirrorFlip],
  ["take_saved.wav", takeSaved],
  ["speed_tick.wav", speedTick],
  ["tap.wav", tap],
  ["error.wav", error]
];

let total = 0;
for (const [name, samples] of all) {
  total += writeWav(name, samples);
}
console.log(`[gen-sfx] Generated ${all.length} Broadcast Studio SFX WAV files (${(total / 1024).toFixed(1)} KB total)`);
