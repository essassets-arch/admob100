import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(__dirname, "../..");
const unityAudioDir = path.join(repoRoot, "unity", "games", "game_021_carrom_clash", "Assets", "Resources", "Audio");
fs.mkdirSync(unityAudioDir, { recursive: true });

const SR = 44100;

function randNoise(seedObj) {
  seedObj.s = (seedObj.s * 1664525 + 1013904223) >>> 0;
  return ((seedObj.s & 0xffff) / 32768) - 1;
}

function softLimit(x) {
  return Math.tanh(x * 1.12);
}

function writeWav16(filePath, samples) {
  const numSamples = samples.length;
  const dataBytes = numSamples * 2;
  const buf = Buffer.alloc(44 + dataBytes);
  buf.write("RIFF", 0);
  buf.writeUInt32LE(36 + dataBytes, 4);
  buf.write("WAVE", 8);
  buf.write("fmt ", 12);
  buf.writeUInt32LE(16, 16); // PCM
  buf.writeUInt16LE(1, 20);  // linear PCM
  buf.writeUInt16LE(1, 22);  // mono
  buf.writeUInt32LE(SR, 24);
  buf.writeUInt32LE(SR * 2, 28);
  buf.writeUInt16LE(2, 32);
  buf.writeUInt16LE(16, 34);
  buf.write("data", 36);
  buf.writeUInt32LE(dataBytes, 40);
  for (let i = 0; i < numSamples; i++) {
    const s = Math.max(-1, Math.min(1, softLimit(samples[i])));
    buf.writeInt16LE(Math.round(s * 32767), 44 + i * 2);
  }
  fs.writeFileSync(filePath, buf);
}

function synthWoodTap() {
  const len = Math.floor(SR * 0.125);
  const out = new Float32Array(len);
  const rng = { s: 101 };
  let lp = 0;
  for (let i = 0; i < len; i++) {
    const t = i / SR;
    const raw = randNoise(rng);
    lp = lp * 0.65 + raw * 0.35;
    const transient = (raw - lp) * Math.exp(-t * 140) * 0.34;
    const body = Math.sin(2 * Math.PI * 340 * t) * Math.exp(-t * 34) * 0.44;
    const woody = (Math.sin(2 * Math.PI * 1540 * t) * 0.52 + Math.sin(2 * Math.PI * 2960 * t) * 0.24) * Math.exp(-t * 64);
    out[i] = (transient + body + woody) * 0.94;
  }
  return out;
}

function synthPowderSlide() {
  const len = Math.floor(SR * 0.165);
  const out = new Float32Array(len);
  const rng = { s: 7919 };
  let lp1 = 0;
  let lp2 = 0;
  for (let i = 0; i < len; i++) {
    const t = i / SR;
    const env = Math.sin(Math.PI * (t / 0.165));
    const raw = randNoise(rng);
    lp1 = lp1 * 0.78 + raw * 0.22;
    lp2 = lp2 * 0.45 + raw * 0.55;
    const silky = (lp2 - lp1) * 1.45;
    const glide = Math.sin(2 * Math.PI * 460 * t) * 0.06;
    out[i] = (silky * 0.58 + glide) * env;
  }
  return out;
}

function synthAimTick() {
  const len = Math.floor(SR * 0.068);
  const out = new Float32Array(len);
  for (let i = 0; i < len; i++) {
    const t = i / SR;
    const env = Math.exp(-t * 82);
    out[i] = (Math.sin(2 * Math.PI * 1240 * t) * 0.52 + Math.sin(2 * Math.PI * 2480 * t) * 0.22 + Math.sin(2 * Math.PI * 390 * t) * 0.34) * env * 0.85;
  }
  return out;
}

function synthStrikerFlick() {
  const len = Math.floor(SR * 0.185);
  const out = new Float32Array(len);
  const rng = { s: 31337 };
  let lp = 0;
  for (let i = 0; i < len; i++) {
    const t = i / SR;
    const raw = randNoise(rng);
    lp = lp * 0.72 + raw * 0.28;
    const snap = (Math.sin(2 * Math.PI * 2320 * t) * 0.54 + Math.sin(2 * Math.PI * 4250 * t) * 0.26 + raw * 0.24) * Math.exp(-t * 78);
    const acrylic = Math.sin(2 * Math.PI * 430 * t) * Math.exp(-t * 36) * 0.44;
    const powderWhoosh = (raw - lp) * Math.exp(-t * 22) * 0.26;
    out[i] = (snap + acrylic + powderWhoosh) * 0.96;
  }
  return out;
}

function synthClack(profile) {
  const dur = profile === "hard" ? 0.26 : profile === "mid" ? 0.165 : 0.135;
  const len = Math.floor(SR * dur);
  const out = new Float32Array(len);
  const rng = { s: profile === "hard" ? 991 : profile === "mid" ? 557 : 223 };
  const f1 = profile === "hard" ? 2080 : profile === "mid" ? 1920 : 1680;
  const f2 = f1 * 1.88;
  const ply1 = profile === "hard" ? 490 : 535;
  const ply2 = profile === "hard" ? 245 : 275;
  const gain = profile === "hard" ? 1.0 : profile === "mid" ? 0.90 : 0.68;

  for (let i = 0; i < len; i++) {
    const t = i / SR;
    const raw = randNoise(rng);
    const sharp = (Math.sin(2 * Math.PI * f1 * t) * 0.52 + Math.sin(2 * Math.PI * f2 * t) * 0.28 + raw * 0.24) * Math.exp(-t * 62);
    const birchBox = (Math.sin(2 * Math.PI * ply1 * t) * 0.34 + Math.sin(2 * Math.PI * ply2 * t) * 0.30) * Math.exp(-t * 26);
    let scatter = 0;
    if (profile === "hard") {
      // Secondary micro-clacks for authentic break-shot rack scatter
      const taps = [0.024, 0.052, 0.088];
      for (let k = 0; k < taps.length; k++) {
        if (t > taps[k]) {
          const lt = t - taps[k];
          scatter += (Math.sin(2 * Math.PI * (1820 + k * 210) * lt) * 0.36 + Math.sin(2 * Math.PI * 470 * lt) * 0.22) * Math.exp(-lt * 70) * (0.72 - k * 0.16);
        }
      }
    }
    out[i] = (sharp + birchBox + scatter) * gain;
  }
  return out;
}

function synthCushion(hard) {
  const dur = hard ? 0.195 : 0.15;
  const len = Math.floor(SR * dur);
  const out = new Float32Array(len);
  const rng = { s: hard ? 809 : 409 };
  for (let i = 0; i < len; i++) {
    const t = i / SR;
    const thud = (Math.sin(2 * Math.PI * (hard ? 172 : 195) * t) * 0.68 + Math.sin(2 * Math.PI * (hard ? 360 : 410) * t) * 0.30) * Math.exp(-t * (hard ? 24 : 32));
    const slap = randNoise(rng) * Math.exp(-t * 95) * (hard ? 0.28 : 0.16);
    out[i] = (thud + slap) * (hard ? 0.96 : 0.72);
  }
  return out;
}

function synthPocket(variant) {
  const len = Math.floor(SR * 0.32);
  const out = new Float32Array(len);
  const rng = { s: variant === 1 ? 1231 : 2477 };
  const pShift = variant === 1 ? 1.0 : 0.93;
  for (let i = 0; i < len; i++) {
    const t = i / SR;
    const netSwish = randNoise(rng) * Math.exp(-t * 24) * 0.22;
    const d1 = (Math.sin(2 * Math.PI * 355 * pShift * t) * 0.48 + Math.sin(2 * Math.PI * 1440 * pShift * t) * 0.32) * Math.exp(-t * 34);
    let d2 = 0;
    if (t > 0.078) {
      const lt = t - 0.078;
      d2 = (Math.sin(2 * Math.PI * 272 * pShift * lt) * 0.44 + Math.sin(2 * Math.PI * 1190 * pShift * lt) * 0.26) * Math.exp(-lt * 30);
    }
    let d3 = 0;
    if (t > 0.152) {
      const lt2 = t - 0.152;
      d3 = Math.sin(2 * Math.PI * 202 * pShift * lt2) * Math.exp(-lt2 * 26) * 0.34;
    }
    out[i] = (netSwish + d1 + d2 + d3) * 0.96;
  }
  return out;
}

function synthFoulKnock() {
  const len = Math.floor(SR * 0.32);
  const out = new Float32Array(len);
  for (let i = 0; i < len; i++) {
    const t = i / SR;
    const k1 = (Math.sin(2 * Math.PI * 192 * t) * 0.68 + Math.sin(2 * Math.PI * 384 * t) * 0.22) * Math.exp(-t * 26);
    let k2 = 0;
    if (t > 0.12) {
      const lt = t - 0.12;
      k2 = (Math.sin(2 * Math.PI * 146 * lt) * 0.70 + Math.sin(2 * Math.PI * 292 * lt) * 0.20) * Math.exp(-lt * 22);
    }
    out[i] = (k1 + k2) * 0.94;
  }
  return out;
}

function synthSantoorChord(freqs, durSec, gain, withClasp = false) {
  const len = Math.floor(SR * durSec);
  const out = new Float32Array(len);
  const rng = { s: 4441 };
  for (let i = 0; i < len; i++) {
    const t = i / SR;
    let sum = 0;
    if (withClasp && t < 0.06) {
      sum += (Math.sin(2 * Math.PI * 1880 * t) * 0.42 + randNoise(rng) * 0.16) * Math.exp(-t * 95);
    }
    const baseOff = withClasp ? 0.036 : 0;
    for (let k = 0; k < freqs.length; k++) {
      const delay = baseOff + k * 0.056;
      if (t < delay) continue;
      const lt = t - delay;
      const env = Math.exp(-lt * 4.8);
      const strike = Math.exp(-lt * 34);
      const f = freqs[k];
      sum += (Math.sin(2 * Math.PI * f * lt) * env
            + Math.sin(2 * Math.PI * f * 2 * lt) * env * 0.34
            + Math.sin(2 * Math.PI * f * 3 * lt) * strike * 0.24);
    }
    out[i] = sum * gain;
  }
  return out;
}

function synthLoungeAmbienceLoop() {
  // Seamless 8-second warm Heritage Club acoustic tanpura/santoor pad (quiet Lobby background)
  const durSec = 8.0;
  const len = Math.floor(SR * durSec);
  const out = new Float32Array(len);
  // Frequencies snapped to integer cycles over 8.0s for click-free seamless looping!
  const fRoot = 146.875;  // D3 (1175 cycles / 8s)
  const fFifth = 220.0;   // A3 (1760 cycles / 8s)
  const fOct = 293.75;    // D4 (2350 cycles / 8s)
  const fThird = 370.0;   // F#4 (2960 cycles / 8s)
  for (let i = 0; i < len; i++) {
    const t = i / SR;
    const swell1 = 0.65 + 0.35 * Math.sin(2 * Math.PI * 0.25 * t);
    const swell2 = 0.65 + 0.35 * Math.cos(2 * Math.PI * 0.375 * t);
    const drone = Math.sin(2 * Math.PI * fRoot * t) * 0.26
                + Math.sin(2 * Math.PI * fFifth * t) * 0.18 * swell1
                + Math.sin(2 * Math.PI * fOct * t) * 0.12 * swell2
                + Math.sin(2 * Math.PI * fThird * t) * 0.05 * swell1 * swell2;
    out[i] = drone * 0.36;
  }
  return out;
}

const files = [
  ["sfx_ui_wood_tap.wav", synthWoodTap()],
  ["sfx_powder_slide.wav", synthPowderSlide()],
  ["sfx_aim_tick.wav", synthAimTick()],
  ["sfx_striker_flick.wav", synthStrikerFlick()],
  ["sfx_clack_soft.wav", synthClack("soft")],
  ["sfx_clack_mid.wav", synthClack("mid")],
  ["sfx_clack_hard.wav", synthClack("hard")],
  ["sfx_rail_cushion_soft.wav", synthCushion(false)],
  ["sfx_rail_cushion_hard.wav", synthCushion(true)],
  ["sfx_pocket_drop_1.wav", synthPocket(1)],
  ["sfx_pocket_drop_2.wav", synthPocket(2)],
  ["sfx_queen_santoor.wav", synthSantoorChord([587.33, 739.99, 880.0, 1174.66], 0.65, 0.34, false)],
  ["sfx_foul_knock.wav", synthFoulKnock()],
  ["sfx_kitbox_open.wav", synthSantoorChord([523.25, 659.25, 783.99, 1046.5], 0.58, 0.32, true)],
  ["sfx_victory_club.wav", synthSantoorChord([523.25, 659.25, 783.99, 987.77, 1046.5, 1318.51], 0.95, 0.28, false)],
  ["amb_club_lounge_loop.wav", synthLoungeAmbienceLoop()],
];

let totalBytes = 0;
for (const [name, samples] of files) {
  const dest = path.join(unityAudioDir, name);
  writeWav16(dest, samples);
  const sz = fs.statSync(dest).size;
  totalBytes += sz;
  console.log(`WAV OK: ${name} (${(sz / 1024).toFixed(1)} KB)`);
}
console.log(`ALL ${files.length} MULTI-VELOCITY CARROM AUDIO WAVS BAKED (${(totalBytes / 1024).toFixed(1)} KB total) -> ${unityAudioDir}`);
