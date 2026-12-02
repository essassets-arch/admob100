import fs from "node:fs";
import path from "node:path";

const SAMPLE_RATE = 44100;
const OUT_DIR = path.resolve("unity/games/game_021_carrom_clash/Assets/Resources/Audio");

// Deterministic PRNG for repeatable studio acoustics
function createRng(seed) {
  let s = seed >>> 0;
  return () => {
    s = (s * 1664525 + 1013904223) >>> 0;
    return s / 4294967296;
  };
}

function softClip(x, drive = 1.0) {
  return Math.tanh(x * drive) / Math.tanh(drive);
}

// 2nd-order biquad bandpass/lowpass/highpass filter
function biquadFilter(input, type, freq, q) {
  const out = new Float64Array(input.length);
  const w0 = (2 * Math.PI * freq) / SAMPLE_RATE;
  const cosW0 = Math.cos(w0);
  const sinW0 = Math.sin(w0);
  const alpha = sinW0 / (2 * q);

  let b0, b1, b2, a0, a1, a2;
  if (type === "bandpass") {
    b0 = alpha;
    b1 = 0;
    b2 = -alpha;
    a0 = 1 + alpha;
    a1 = -2 * cosW0;
    a2 = 1 - alpha;
  } else if (type === "lowpass") {
    b0 = (1 - cosW0) / 2;
    b1 = 1 - cosW0;
    b2 = (1 - cosW0) / 2;
    a0 = 1 + alpha;
    a1 = -2 * cosW0;
    a2 = 1 - alpha;
  } else {
    // highpass
    b0 = (1 + cosW0) / 2;
    b1 = -(1 + cosW0);
    b2 = (1 + cosW0) / 2;
    a0 = 1 + alpha;
    a1 = -2 * cosW0;
    a2 = 1 - alpha;
  }

  let x1 = 0, x2 = 0, y1 = 0, y2 = 0;
  for (let i = 0; i < input.length; i++) {
    const x0 = input[i];
    const y0 = (b0 * x0 + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2) / a0;
    out[i] = y0;
    x2 = x1;
    x1 = x0;
    y2 = y1;
    y1 = y0;
  }
  return out;
}

// Add modal hardwood/acrylic impulse into buffer at offsetSec
function addModalHit(buf, offsetSec, modes, gain, noiseMs, noiseFreq, noiseQ, rng) {
  const start = Math.floor(offsetSec * SAMPLE_RATE);
  const maxLen = buf.length;
  if (start >= maxLen) return;

  // Short Hertzian contact transient
  const nSamples = Math.min(maxLen - start, Math.floor((noiseMs / 1000) * SAMPLE_RATE));
  if (nSamples > 0) {
    const raw = new Float64Array(nSamples);
    for (let i = 0; i < nSamples; i++) {
      const t = i / SAMPLE_RATE;
      const env = Math.exp(-t / (noiseMs / 3800));
      raw[i] = (rng() * 2 - 1) * env;
    }
    const filtered = biquadFilter(raw, "bandpass", noiseFreq, noiseQ);
    for (let i = 0; i < nSamples; i++) {
      buf[start + i] += filtered[i] * gain * 0.85;
    }
  }

  // Modal circular plate + wooden cavity partials
  for (const m of modes) {
    const phase0 = rng() * Math.PI * 0.35;
    const decaySamples = Math.min(maxLen - start, Math.floor(m.decay * 6.5 * SAMPLE_RATE));
    for (let i = 0; i < decaySamples; i++) {
      const t = i / SAMPLE_RATE;
      const attack = Math.min(1, t / 0.00045);
      const env = attack * Math.exp(-t / m.decay);
      // Slight downward pitch settle typical of hardwood impact
      const freqNow = m.freq * (1 + 0.012 * Math.exp(-t / 0.004));
      buf[start + i] += Math.sin(2 * Math.PI * freqNow * t + phase0) * m.amp * env * gain;
    }
  }
}

// Warm plucked acoustic santoor/harp string (damped harmonics + wooden bridge body)
function addAcousticPluck(buf, offsetSec, freq, durSec, gain, rng) {
  const start = Math.floor(offsetSec * SAMPLE_RATE);
  const len = Math.min(buf.length - start, Math.floor(durSec * SAMPLE_RATE));
  if (len <= 0) return;
  const harmonics = [
    { mult: 1.0, amp: 1.0, tau: durSec * 0.42 },
    { mult: 2.001, amp: 0.48, tau: durSec * 0.28 },
    { mult: 3.003, amp: 0.24, tau: durSec * 0.18 },
    { mult: 4.006, amp: 0.12, tau: durSec * 0.11 },
    { mult: 5.01, amp: 0.06, tau: durSec * 0.07 },
  ];
  for (const h of harmonics) {
    const ph = rng() * 0.4;
    for (let i = 0; i < len; i++) {
      const t = i / SAMPLE_RATE;
      const att = Math.min(1, t / 0.0025);
      const env = att * Math.exp(-t / h.tau);
      buf[start + i] += Math.sin(2 * Math.PI * freq * h.mult * t + ph) * h.amp * env * gain;
    }
  }
  // Soft mallet/hammer wooden tap at string onset
  addModalHit(buf, offsetSec, [{ freq: 1850, amp: 0.12, decay: 0.009 }], gain * 0.35, 3, 2400, 1.4, rng);
}

// Simple short warm wooden room convolution (early reflections only -> silky, never muddy)
function addStudioRoomAmbience(buf, wetMix = 0.14) {
  const taps = [
    { ms: 7.2, gain: 0.38 },
    { ms: 13.8, gain: 0.26 },
    { ms: 21.5, gain: 0.17 },
    { ms: 33.0, gain: 0.10 },
    { ms: 47.4, gain: 0.05 },
  ];
  const wet = new Float64Array(buf.length);
  for (const tap of taps) {
    const d = Math.floor((tap.ms / 1000) * SAMPLE_RATE);
    for (let i = d; i < buf.length; i++) {
      wet[i] += buf[i - d] * tap.gain;
    }
  }
  const warmWet = biquadFilter(wet, "lowpass", 3600, 0.707);
  const out = new Float64Array(buf.length);
  for (let i = 0; i < buf.length; i++) {
    out[i] = buf[i] + warmWet[i] * wetMix;
  }
  return out;
}

// Master to target peak (linear 0..1) and write 16-bit PCM Mono WAV
function writeWavMono(fileName, samples, targetPeak = 0.82) {
  let maxAbs = 0;
  for (let i = 0; i < samples.length; i++) {
    const a = Math.abs(samples[i]);
    if (a > maxAbs) maxAbs = a;
  }
  const scale = maxAbs > 1e-6 ? targetPeak / maxAbs : 1.0;

  // Apply gentle 2ms fade-in/out to guarantee zero clicks
  const fadeN = Math.min(Math.floor(samples.length * 0.1), Math.floor(0.002 * SAMPLE_RATE));
  const pcm = Buffer.alloc(samples.length * 2);
  for (let i = 0; i < samples.length; i++) {
    let v = softClip(samples[i] * scale, 1.15);
    if (i < fadeN) v *= i / fadeN;
    if (i >= samples.length - fadeN) v *= (samples.length - 1 - i) / fadeN;
    const clamped = Math.max(-1, Math.min(1, v));
    pcm.writeInt16LE(Math.round(clamped * 32767), i * 2);
  }

  const header = Buffer.alloc(44);
  header.write("RIFF", 0);
  header.writeUInt32LE(36 + pcm.length, 4);
  header.write("WAVE", 8);
  header.write("fmt ", 12);
  header.writeUInt32LE(16, 16);
  header.writeUInt16LE(1, 20); // PCM
  header.writeUInt16LE(1, 22); // Mono
  header.writeUInt32LE(SAMPLE_RATE, 24);
  header.writeUInt32LE(SAMPLE_RATE * 2, 28);
  header.writeUInt16LE(2, 32);
  header.writeUInt16LE(16, 34);
  header.write("data", 36);
  header.writeUInt32LE(pcm.length, 40);

  const outPath = path.join(OUT_DIR, fileName);
  fs.writeFileSync(outPath, Buffer.concat([header, pcm]));
  return outPath;
}

// 1. Multi-velocity Carrom hardwood/acrylic coin clacks (crisp tactile wood-on-acrylic, zero harsh tin!)
function genClack(fileName, seed, intensity, targetPeak) {
  const rng = createRng(seed);
  const buf = new Float64Array(Math.floor(0.22 * SAMPLE_RATE));
  const pitchShift = 0.94 + intensity * 0.11;
  const modes = [
    { freq: 295 * pitchShift, amp: 0.42, decay: 0.028 },   // Plywood bed cavity resonance
    { freq: 1140 * pitchShift, amp: 0.85, decay: 0.016 },  // Turned wood coin primary mode
    { freq: 2290 * pitchShift, amp: 0.72, decay: 0.010 },  // Crisp acrylic striker harmonic
    { freq: 3680 * pitchShift, amp: 0.46, decay: 0.0065 }, // Glossy lacquer click sheen
    { freq: 5150 * pitchShift, amp: 0.22, decay: 0.0040 }, // Subtle air transient
  ];
  addModalHit(buf, 0.001, modes, 1.0, 4.5 + intensity * 3.0, 2600 + intensity * 900, 1.2, rng);
  // Subtle micro-double-click on hard breaks
  if (intensity > 0.75) {
    addModalHit(buf, 0.012, modes.map((m) => ({ ...m, freq: m.freq * 1.04 })), 0.34, 3.0, 3200, 1.4, rng);
  }
  const mastered = addStudioRoomAmbience(biquadFilter(buf, "lowpass", 8800, 0.72), 0.13);
  writeWavMono(fileName, mastered, targetPeak);
}

// 2. Mahogany frame cushion bounce (deep warm wood thump)
function genCushion(fileName, seed, hard, targetPeak) {
  const rng = createRng(seed);
  const buf = new Float64Array(Math.floor(0.20 * SAMPLE_RATE));
  const modes = [
    { freq: hard ? 158 : 138, amp: 1.0, decay: 0.036 },
    { freq: hard ? 315 : 275, amp: 0.62, decay: 0.022 },
    { freq: hard ? 640 : 540, amp: 0.34, decay: 0.012 },
    { freq: hard ? 1480 : 1220, amp: 0.18, decay: 0.007 },
  ];
  addModalHit(buf, 0.001, modes, 1.0, hard ? 6.5 : 4.5, hard ? 950 : 720, 1.0, rng);
  const mastered = addStudioRoomAmbience(biquadFilter(buf, "lowpass", 4200, 0.75), 0.15);
  writeWavMono(fileName, mastered, targetPeak);
}

// 3. Corner Pocket Drop (wooden hole rim -> hollow well -> soft mesh net settle)
function genPocketDrop(fileName, seed) {
  const rng = createRng(seed);
  const buf = new Float64Array(Math.floor(0.38 * SAMPLE_RATE));
  // Lip wood tick
  addModalHit(buf, 0.002, [
    { freq: 420, amp: 0.45, decay: 0.022 },
    { freq: 1320, amp: 0.70, decay: 0.011 },
    { freq: 2740, amp: 0.36, decay: 0.006 },
  ], 0.82, 4.0, 1900, 1.3, rng);
  // Hollow cup thump as coin drops into pocket net
  addModalHit(buf, 0.044, [
    { freq: 185, amp: 0.95, decay: 0.052 },
    { freq: 340, amp: 0.58, decay: 0.030 },
    { freq: 720, amp: 0.25, decay: 0.015 },
  ], 1.0, 9.0, 620, 0.9, rng);
  // Gentle secondary settle clink against pocketed coins in cotton mesh
  addModalHit(buf, 0.108, [
    { freq: 980, amp: 0.38, decay: 0.014 },
    { freq: 2040, amp: 0.28, decay: 0.008 },
    { freq: 260, amp: 0.32, decay: 0.028 },
  ], 0.52, 5.0, 1400, 1.1, rng);
  addModalHit(buf, 0.165, [
    { freq: 1120, amp: 0.22, decay: 0.010 },
    { freq: 220, amp: 0.20, decay: 0.020 },
  ], 0.28, 3.0, 1200, 1.2, rng);

  const mastered = addStudioRoomAmbience(biquadFilter(buf, "lowpass", 6500, 0.72), 0.16);
  writeWavMono(fileName, mastered, 0.80);
}

// 4. Fine Boric-Acid Powder Slide (silky filtered pink noise brush)
function genPowderSlide() {
  const rng = createRng(4041);
  const len = Math.floor(0.24 * SAMPLE_RATE);
  const raw = new Float64Array(len);
  let b0 = 0, b1 = 0, b2 = 0;
  for (let i = 0; i < len; i++) {
    const white = rng() * 2 - 1;
    b0 = 0.997 * b0 + white * 0.029;
    b1 = 0.985 * b1 + white * 0.032;
    b2 = 0.950 * b2 + white * 0.048;
    const pink = b0 + b1 + b2 + white * 0.18;
    const u = i / len;
    const env = Math.sin(Math.PI * u) * Math.exp(-u * 1.1);
    raw[i] = pink * env;
  }
  const silk = biquadFilter(biquadFilter(raw, "bandpass", 3400, 0.85), "lowpass", 6800, 0.7);
  writeWavMono("sfx_powder_slide.wav", silk, 0.52);
}

// 5. Striker Flick (clean fingernail-on-acrylic snap + silky micro-glide)
function genStrikerFlick() {
  const rng = createRng(5051);
  const len = Math.floor(0.18 * SAMPLE_RATE);
  const buf = new Float64Array(len);
  // Tactile finger-nail acrylic snap
  addModalHit(buf, 0.001, [
    { freq: 340, amp: 0.40, decay: 0.018 },
    { freq: 1620, amp: 0.85, decay: 0.011 },
    { freq: 3180, amp: 0.55, decay: 0.006 },
  ], 0.95, 3.5, 2900, 1.3, rng);
  // Silky acrylic glide tail
  const glide = new Float64Array(len);
  for (let i = 0; i < len; i++) {
    const t = i / SAMPLE_RATE;
    const env = Math.exp(-Math.max(0, t - 0.006) / 0.045) * (t > 0.004 ? 1 : 0);
    glide[i] = (rng() * 2 - 1) * env;
  }
  const fGlide = biquadFilter(glide, "bandpass", 3600, 1.1);
  for (let i = 0; i < len; i++) buf[i] += fGlide[i] * 0.24;
  writeWavMono("sfx_striker_flick.wav", addStudioRoomAmbience(buf, 0.11), 0.78);
}

// 6. Boutique Walnut UI Tap, Aim Tick & Wheel Pin Tick (Apple Arcade tactile woodblock)
function genWoodClick(fileName, seed, baseFreq, durSec, peak) {
  const rng = createRng(seed);
  const buf = new Float64Array(Math.floor(durSec * SAMPLE_RATE));
  addModalHit(buf, 0.001, [
    { freq: baseFreq * 0.52, amp: 0.42, decay: 0.014 },
    { freq: baseFreq, amp: 0.95, decay: 0.0095 },
    { freq: baseFreq * 2.12, amp: 0.36, decay: 0.0050 },
  ], 1.0, 2.2, baseFreq * 1.8, 1.6, rng);
  const warm = biquadFilter(buf, "lowpass", 5200, 0.72);
  writeWavMono(fileName, addStudioRoomAmbience(warm, 0.08), peak);
}

// 7. Dignified Double Hollow-Walnut Foul Knock (unmistakable, classy — zero cartoon buzzer)
function genFoulKnock() {
  const rng = createRng(7071);
  const buf = new Float64Array(Math.floor(0.42 * SAMPLE_RATE));
  addModalHit(buf, 0.005, [
    { freq: 215, amp: 1.0, decay: 0.055 },
    { freq: 430, amp: 0.44, decay: 0.028 },
    { freq: 890, amp: 0.18, decay: 0.014 },
  ], 0.95, 5.5, 620, 1.1, rng);
  addModalHit(buf, 0.135, [
    { freq: 162, amp: 1.0, decay: 0.075 },
    { freq: 325, amp: 0.42, decay: 0.036 },
    { freq: 680, amp: 0.15, decay: 0.016 },
  ], 0.92, 6.0, 500, 1.1, rng);
  const mastered = addStudioRoomAmbience(biquadFilter(buf, "lowpass", 3200, 0.72), 0.18);
  writeWavMono("sfx_foul_knock.wav", mastered, 0.76);
}

// 8. Warm Acoustic Santoor/Harp Queen Chime (D-Maj9 velvet arpeggio)
function genQueenSantoor() {
  const rng = createRng(8081);
  const buf = new Float64Array(Math.floor(1.05 * SAMPLE_RATE));
  const notes = [587.33, 739.99, 880.0, 1108.73, 1318.51]; // D5, F#5, A5, C#6, E6
  notes.forEach((f, idx) => {
    addAcousticPluck(buf, 0.01 + idx * 0.055, f, 0.72, 0.55 - idx * 0.04, rng);
  });
  const mastered = addStudioRoomAmbience(biquadFilter(buf, "lowpass", 7200, 0.7), 0.22);
  writeWavMono("sfx_queen_santoor.wav", mastered, 0.74);
}

// 9. Kit Box / Reward Open (warm velvet harmonic swell + gentle wooden latch)
function genKitBoxOpen() {
  const rng = createRng(9091);
  const buf = new Float64Array(Math.floor(0.95 * SAMPLE_RATE));
  addModalHit(buf, 0.005, [
    { freq: 380, amp: 0.55, decay: 0.020 },
    { freq: 1450, amp: 0.48, decay: 0.011 },
  ], 0.65, 3.5, 1800, 1.2, rng);
  const chord = [523.25, 659.25, 783.99, 1046.5];
  chord.forEach((f, i) => addAcousticPluck(buf, 0.04 + i * 0.048, f, 0.65, 0.48, rng));
  const mastered = addStudioRoomAmbience(biquadFilter(buf, "lowpass", 6800, 0.7), 0.22);
  writeWavMono("sfx_kitbox_open.wav", mastered, 0.72);
}

// 10. Victory Club Fanfare (classy acoustic harp/marimba chord cadence)
function genVictoryClub() {
  const rng = createRng(10101);
  const buf = new Float64Array(Math.floor(1.55 * SAMPLE_RATE));
  const notes = [
    { t: 0.01, f: 440.0, g: 0.52 },
    { t: 0.09, f: 554.37, g: 0.54 },
    { t: 0.17, f: 659.25, g: 0.58 },
    { t: 0.26, f: 880.0, g: 0.68 },
    { t: 0.26, f: 440.0, g: 0.42 },
    { t: 0.35, f: 1108.73, g: 0.46 },
  ];
  for (const n of notes) addAcousticPluck(buf, n.t, n.f, 0.95, n.g, rng);
  const mastered = addStudioRoomAmbience(biquadFilter(buf, "lowpass", 6800, 0.7), 0.24);
  writeWavMono("sfx_victory_club.wav", mastered, 0.76);
}

// 11. Realistic Brushed-Gold Coin Clink
function genCoinClink() {
  const rng = createRng(11111);
  const buf = new Float64Array(Math.floor(0.26 * SAMPLE_RATE));
  addModalHit(buf, 0.002, [
    { freq: 3420, amp: 0.62, decay: 0.048 },
    { freq: 5180, amp: 0.44, decay: 0.032 },
    { freq: 7240, amp: 0.24, decay: 0.018 },
  ], 0.85, 2.0, 4800, 2.0, rng);
  const mastered = addStudioRoomAmbience(biquadFilter(buf, "lowpass", 9200, 0.7), 0.12);
  writeWavMono("sfx_coin_fly_clink.wav", mastered, 0.62);
}

// 12. Ultra-Smooth Seamlessly Looping Velvet Club Lounge Ambience (-28dB subtle acoustic chord bed)
function genLoungeAmbience() {
  const durSec = 8.0; // Exact integer-cycle loop!
  const len = Math.floor(durSec * SAMPLE_RATE);
  const buf = new Float64Array(len);
  const rng = createRng(12121);

  // Warm D-minor9 velvet pad frequencies rounded to exact cycles per 8s for 100% clickless loop!
  const targetFreqs = [146.83, 220.0, 261.63, 329.63, 440.0];
  const amps = [0.32, 0.26, 0.20, 0.15, 0.09];

  for (let k = 0; k < targetFreqs.length; k++) {
    const cycles = Math.round(targetFreqs[k] * durSec);
    const exactFreq = cycles / durSec;
    const lfoCycles = 1 + (k % 2);
    const ph0 = rng() * Math.PI * 2;
    for (let i = 0; i < len; i++) {
      const t = i / SAMPLE_RATE;
      const breath = 0.78 + 0.22 * Math.sin(2 * Math.PI * (lfoCycles / durSec) * t + k);
      buf[i] += Math.sin(2 * Math.PI * exactFreq * t + ph0) * amps[k] * breath;
    }
  }

  // Ultra-subtle warm velvet room air
  const air = new Float64Array(len);
  for (let i = 0; i < len; i++) air[i] = (rng() * 2 - 1) * 0.015;
  const warmAir = biquadFilter(air, "lowpass", 420, 0.7);
  for (let i = 0; i < len; i++) buf[i] += warmAir[i];

  const mastered = biquadFilter(buf, "lowpass", 1100, 0.72);
  writeWavMono("amb_club_lounge_loop.wav", mastered, 0.24);
}

console.log("Synthesizing 18 Hyper-Realistic Carrom Club Acoustic WAVs into:", OUT_DIR);
genClack("sfx_clack_soft.wav", 101, 0.25, 0.62);
genClack("sfx_clack_mid.wav", 102, 0.58, 0.76);
genClack("sfx_clack_hard.wav", 103, 0.96, 0.86);
genCushion("sfx_rail_cushion_soft.wav", 201, false, 0.62);
genCushion("sfx_rail_cushion_hard.wav", 202, true, 0.80);
genPocketDrop("sfx_pocket_drop_1.wav", 301);
genPocketDrop("sfx_pocket_drop_2.wav", 302);
genPowderSlide();
genStrikerFlick();
genWoodClick("sfx_ui_wood_tap.wav", 601, 920, 0.085, 0.56);
genWoodClick("sfx_aim_tick.wav", 602, 1340, 0.060, 0.42);
genWoodClick("sfx_wheel_tick.wav", 603, 1520, 0.065, 0.58);
genFoulKnock();
genQueenSantoor();
genKitBoxOpen();
genVictoryClub();
genCoinClink();
genLoungeAmbience();
console.log("All 18 hyper-realistic acoustic WAV files written cleanly.");
