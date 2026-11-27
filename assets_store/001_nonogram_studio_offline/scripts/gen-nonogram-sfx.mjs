/**
 * Procedural Studio Foley & Audio Synthesizer for #001 Nonogram Duel Studio
 * Generates 18 mastered 44.1kHz 16-bit mono PCM `.wav` cues covering:
 * - Both-way scrolling matchmaking reels (tick, whoosh, lock-left, slam-right, VS gong, countdown go)
 * - Nonogram gameplay (ink stamp, bamboo cross, brush erase, line chime, attack fire, attack hit, gentle knock)
 * - Progression & character gacha (victory fanfare, chest rattle, chest burst, legendary character unlock, UI pop)
 */
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const OUT_DIR = path.resolve(__dirname, "../audio");
fs.mkdirSync(OUT_DIR, { recursive: true });

const SR = 44100;

function writeWav(filename, samples) {
  const numSamples = samples.length;
  const buffer = Buffer.alloc(44 + numSamples * 2);
  buffer.write("RIFF", 0);
  buffer.writeUInt32LE(36 + numSamples * 2, 4);
  buffer.write("WAVE", 8);
  buffer.write("fmt ", 12);
  buffer.writeUInt32LE(16, 16);
  buffer.writeUInt16LE(1, 20); // PCM
  buffer.writeUInt16LE(1, 22); // Mono
  buffer.writeUInt32LE(SR, 24);
  buffer.writeUInt32LE(SR * 2, 28);
  buffer.writeUInt16LE(2, 32);
  buffer.writeUInt16LE(16, 34);
  buffer.write("data", 36);
  buffer.writeUInt32LE(numSamples * 2, 40);

  // Peak normalize safely to -1.5 dB ceiling
  let peak = 0.001;
  for (let i = 0; i < numSamples; i++) {
    const a = Math.abs(samples[i]);
    if (a > peak) peak = a;
  }
  const scale = Math.min(1, 0.85 / peak);

  for (let i = 0; i < numSamples; i++) {
    const v = Math.max(-1, Math.min(1, samples[i] * scale));
    buffer.writeInt16LE(Math.round(v * 32767), 44 + i * 2);
  }
  fs.writeFileSync(path.join(OUT_DIR, filename), buffer);
  return buffer.length;
}

function makeBuf(sec) {
  return new Float64Array(Math.floor(SR * sec));
}

function addTone(buf, startSec, durSec, freqStart, freqEnd, amp, shape = "sine", decay = 6.5) {
  const s0 = Math.floor(startSec * SR);
  const len = Math.floor(durSec * SR);
  let phase = 0;
  for (let i = 0; i < len && s0 + i < buf.length; i++) {
    const t = i / SR;
    const p = i / Math.max(1, len);
    const freq = freqStart + (freqEnd - freqStart) * p;
    phase += (2 * Math.PI * freq) / SR;
    const attack = Math.min(1, i / (0.004 * SR));
    const env = attack * Math.exp(-decay * p) * (1 - Math.pow(p, 8));
    let w = Math.sin(phase);
    if (shape === "triangle") w = (2 / Math.PI) * Math.asin(Math.sin(phase));
    else if (shape === "koto") w = Math.sin(phase) + 0.45 * Math.sin(2 * phase) + 0.2 * Math.sin(3 * phase);
    else if (shape === "wood") w = Math.sin(phase) + 0.35 * Math.sin(2.76 * phase);
    buf[s0 + i] += w * amp * env;
  }
}

function addNoiseBurst(buf, startSec, durSec, amp, cutoffAlpha = 0.2, decay = 8) {
  const s0 = Math.floor(startSec * SR);
  const len = Math.floor(durSec * SR);
  let lp = 0;
  let seed = 1337 + s0;
  for (let i = 0; i < len && s0 + i < buf.length; i++) {
    seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0;
    const raw = (seed / 4294967296) * 2 - 1;
    lp += cutoffAlpha * (raw - lp);
    const p = i / Math.max(1, len);
    const attack = Math.min(1, i / (0.003 * SR));
    buf[s0 + i] += lp * amp * attack * Math.exp(-decay * p);
  }
}

const specs = [
  // === BOTH-WAY MATCHMAKING REELS & CLASH (6) ===
  ["sfx_reel_tick.wav", () => {
    const b = makeBuf(0.055);
    addTone(b, 0, 0.045, 920, 620, 0.75, "wood", 11);
    addNoiseBurst(b, 0, 0.02, 0.22, 0.45, 16);
    return b;
  }],
  ["sfx_reel_whoosh.wav", () => {
    const b = makeBuf(0.32);
    addNoiseBurst(b, 0, 0.3, 0.45, 0.14, 3.5);
    addTone(b, 0, 0.28, 190, 520, 0.38, "sine", 3.2);
    return b;
  }],
  ["sfx_reel_lock_left.wav", () => {
    const b = makeBuf(0.24);
    addTone(b, 0, 0.16, 440, 440, 0.55, "koto", 5.5);
    addTone(b, 0.03, 0.2, 659.25, 659.25, 0.65, "koto", 5.0);
    addTone(b, 0, 0.07, 180, 95, 0.45, "sine", 9);
    return b;
  }],
  ["sfx_reel_slam_right.wav", () => {
    const b = makeBuf(0.38);
    addTone(b, 0, 0.26, 155, 52, 0.9, "sine", 5.2);
    addTone(b, 0, 0.12, 540, 260, 0.45, "wood", 9);
    addNoiseBurst(b, 0, 0.14, 0.42, 0.32, 10);
    addTone(b, 0.02, 0.32, 523.25, 523.25, 0.32, "koto", 4.5);
    return b;
  }],
  ["sfx_vs_clash_gong.wav", () => {
    const b = makeBuf(0.95);
    addTone(b, 0, 0.55, 130.8, 55, 0.9, "sine", 3.8);
    addTone(b, 0, 0.85, 261.63, 258, 0.45, "koto", 2.8);
    addTone(b, 0, 0.85, 392.0, 389, 0.4, "koto", 2.9);
    addTone(b, 0.04, 0.75, 523.25, 525, 0.35, "sine", 3.2);
    addTone(b, 0.08, 0.65, 783.99, 784, 0.3, "triangle", 3.8);
    addNoiseBurst(b, 0, 0.22, 0.38, 0.35, 7);
    return b;
  }],
  ["sfx_countdown_go.wav", () => {
    const b = makeBuf(0.42);
    addTone(b, 0, 0.16, 587.33, 587.33, 0.55, "koto", 5.5);
    addTone(b, 0.07, 0.34, 880, 880, 0.7, "koto", 4.2);
    addTone(b, 0.07, 0.3, 1174.66, 1174.66, 0.35, "sine", 4.8);
    return b;
  }],

  // === NONOGRAM GAMEPLAY FOLEY (7) ===
  ["sfx_ink_stamp.wav", () => {
    const b = makeBuf(0.095);
    addTone(b, 0, 0.08, 340, 210, 0.7, "wood", 9.5);
    addTone(b, 0, 0.06, 680, 520, 0.35, "triangle", 11);
    addNoiseBurst(b, 0, 0.025, 0.2, 0.38, 15);
    return b;
  }],
  ["sfx_cross_bamboo.wav", () => {
    const b = makeBuf(0.07);
    addTone(b, 0, 0.06, 1180, 840, 0.65, "wood", 12);
    addNoiseBurst(b, 0, 0.018, 0.18, 0.55, 18);
    return b;
  }],
  ["sfx_erase_brush.wav", () => {
    const b = makeBuf(0.11);
    addNoiseBurst(b, 0, 0.1, 0.45, 0.22, 6);
    addTone(b, 0, 0.08, 420, 260, 0.25, "sine", 9);
    return b;
  }],
  ["sfx_line_chime.wav", () => {
    const b = makeBuf(0.46);
    addTone(b, 0.0, 0.28, 523.25, 523.25, 0.45, "koto", 4.6);
    addTone(b, 0.06, 0.32, 659.25, 659.25, 0.48, "koto", 4.4);
    addTone(b, 0.12, 0.34, 783.99, 783.99, 0.52, "koto", 4.2);
    addTone(b, 0.18, 0.28, 1046.5, 1046.5, 0.45, "sine", 4.5);
    return b;
  }],
  ["sfx_attack_fire.wav", () => {
    const b = makeBuf(0.42);
    addNoiseBurst(b, 0, 0.36, 0.5, 0.28, 4.2);
    addTone(b, 0, 0.32, 260, 880, 0.55, "triangle", 4.5);
    addTone(b, 0.12, 0.25, 520, 1240, 0.35, "sine", 5.5);
    return b;
  }],
  ["sfx_attack_hit.wav", () => {
    const b = makeBuf(0.32);
    addTone(b, 0, 0.22, 190, 68, 0.85, "sine", 5.5);
    addNoiseBurst(b, 0, 0.24, 0.48, 0.18, 6.5);
    return b;
  }],
  ["sfx_mistake_knock.wav", () => {
    const b = makeBuf(0.18);
    addTone(b, 0, 0.12, 210, 145, 0.65, "wood", 8.5);
    addTone(b, 0.06, 0.11, 165, 120, 0.55, "wood", 9.0);
    return b;
  }],

  // === PROGRESSION, CHESTS & CHARACTER UNLOCKS (5) ===
  ["sfx_victory_fanfare.wav", () => {
    const b = makeBuf(1.05);
    const notes = [523.25, 659.25, 783.99, 1046.5, 1318.5];
    notes.forEach((f, idx) => {
      addTone(b, idx * 0.095, 0.48, f, f, 0.46, "koto", 3.6);
      addTone(b, idx * 0.095, 0.45, f * 0.5, f * 0.5, 0.22, "sine", 3.8);
    });
    return b;
  }],
  ["sfx_chest_rattle.wav", () => {
    const b = makeBuf(0.35);
    addTone(b, 0.0, 0.07, 480, 320, 0.5, "wood", 10);
    addTone(b, 0.09, 0.07, 560, 390, 0.55, "wood", 10);
    addTone(b, 0.18, 0.09, 640, 440, 0.62, "wood", 9);
    return b;
  }],
  ["sfx_chest_burst.wav", () => {
    const b = makeBuf(0.75);
    addTone(b, 0, 0.2, 180, 80, 0.75, "sine", 6);
    addNoiseBurst(b, 0, 0.22, 0.32, 0.4, 8);
    addTone(b, 0.05, 0.45, 587.33, 587.33, 0.45, "koto", 3.8);
    addTone(b, 0.12, 0.5, 880, 880, 0.52, "koto", 3.6);
    addTone(b, 0.2, 0.52, 1174.66, 1174.66, 0.5, "sine", 3.5);
    return b;
  }],
  ["sfx_character_unlock.wav", () => {
    const b = makeBuf(1.15);
    addTone(b, 0, 0.28, 196, 392, 0.5, "sine", 4.0);
    const chord = [523.25, 659.25, 783.99, 987.77, 1046.5, 1567.98];
    chord.forEach((f, idx) => {
      addTone(b, 0.12 + idx * 0.07, 0.62, f, f, 0.42, "koto", 3.0);
    });
    return b;
  }],
  ["sfx_ui_pop.wav", () => {
    const b = makeBuf(0.05);
    addTone(b, 0, 0.045, 620, 860, 0.55, "sine", 13);
    return b;
  }],

  // === INKCLASH SIGNATURE BRAND SONIC IDENTITY & SNAPCHAT-STYLE PUSH CHIME (4) ===
  ["sfx_brand_chime.wav", () => {
    // Unmistakable InkClash 3-Note Ceramic-Wood + Crystal Triad Trademark (E5 -> B5 -> E6)
    const b = makeBuf(0.78);
    addTone(b, 0.0, 0.055, 420, 290, 0.55, "wood", 12);         // Crisp tactile wooden click-attack
    addTone(b, 0.015, 0.36, 659.25, 659.25, 0.55, "koto", 4.8); // E5 ceramic bell
    addTone(b, 0.095, 0.42, 987.77, 987.77, 0.62, "koto", 4.2); // B5 luminous leap
    addTone(b, 0.175, 0.58, 1318.51, 1318.51, 0.72, "koto", 3.4); // E6 signature crown shimmer
    addTone(b, 0.175, 0.55, 2637.02, 2637.02, 0.20, "sine", 4.6); // High crystal sparkle
    addTone(b, 0.175, 0.45, 329.63, 329.63, 0.28, "sine", 4.0);   // Warm low-mid body
    return b;
  }],
  ["brand_notify.wav", () => {
    // Dedicated OS Push Notification Audio (Android res/raw & iOS .caf source — crisp, instant recognition!)
    const b = makeBuf(0.56);
    addTone(b, 0.0, 0.04, 520, 340, 0.5, "wood", 14);
    addTone(b, 0.01, 0.24, 659.25, 659.25, 0.52, "koto", 5.5);
    addTone(b, 0.08, 0.28, 987.77, 987.77, 0.60, "koto", 5.0);
    addTone(b, 0.15, 0.38, 1318.51, 1318.51, 0.70, "koto", 4.2);
    return b;
  }],
  ["sfx_char_jump.wav", () => {
    const b = makeBuf(0.22);
    addTone(b, 0, 0.16, 280, 740, 0.62, "sine", 6.5);
    addTone(b, 0.03, 0.14, 560, 1120, 0.28, "triangle", 7.5);
    return b;
  }],
  ["sfx_emote_pop.wav", () => {
    const b = makeBuf(0.14);
    addTone(b, 0, 0.06, 480, 960, 0.60, "sine", 10);
    addTone(b, 0.04, 0.09, 880, 1320, 0.48, "koto", 8.5);
    return b;
  }],

  // === DAILY REWARDS, LEVEL-UP, PIXEL-ART REVEAL & SHARE SNAP (4) ===
  ["sfx_daily_claim.wav", () => {
    const b = makeBuf(0.88);
    const notes = [587.33, 739.99, 880, 1174.66, 1479.98];
    notes.forEach((f, idx) => {
      addTone(b, idx * 0.075, 0.42, f, f, 0.48, "koto", 4.0);
    });
    return b;
  }],
  ["sfx_level_up.wav", () => {
    const b = makeBuf(1.1);
    const notes = [523.25, 659.25, 783.99, 1046.5, 1318.51, 1567.98];
    notes.forEach((f, idx) => {
      addTone(b, idx * 0.08, 0.55, f, f, 0.44, "koto", 3.2);
      addTone(b, idx * 0.08, 0.50, f * 0.5, f * 0.5, 0.22, "sine", 3.6);
    });
    return b;
  }],
  ["sfx_art_reveal.wav", () => {
    const b = makeBuf(0.95);
    const harp = [523.25, 587.33, 659.25, 783.99, 880, 1046.5, 1174.66, 1318.51];
    harp.forEach((f, idx) => {
      addTone(b, idx * 0.055, 0.52, f, f, 0.36, "koto", 3.5);
    });
    return b;
  }],
  ["sfx_share_snap.wav", () => {
    const b = makeBuf(0.28);
    addNoiseBurst(b, 0, 0.045, 0.65, 0.65, 18);
    addTone(b, 0.04, 0.22, 987.77, 1318.51, 0.55, "koto", 6.0);
    return b;
  }],

  // === EXPRESSIVE CHARACTER VOICE BARKS (4 PERSONALITY ARCHETYPES) ===
  ["sfx_voice_playful.wav", () => {
    const b = makeBuf(0.32);
    addTone(b, 0.0, 0.11, 520, 780, 0.55, "triangle", 7.5);
    addTone(b, 0.09, 0.18, 690, 990, 0.62, "koto", 6.2);
    addTone(b, 0.09, 0.16, 1380, 1620, 0.22, "sine", 7.5);
    return b;
  }],
  ["sfx_voice_mystic.wav", () => {
    const b = makeBuf(0.42);
    addTone(b, 0.0, 0.26, 620, 740, 0.45, "sine", 4.5);
    addTone(b, 0.10, 0.30, 880, 1046.5, 0.50, "koto", 4.0);
    return b;
  }],
  ["sfx_voice_noble.wav", () => {
    const b = makeBuf(0.36);
    addTone(b, 0.0, 0.14, 240, 360, 0.70, "wood", 6.5);
    addTone(b, 0.08, 0.24, 392, 523.25, 0.60, "koto", 4.8);
    return b;
  }],
  ["sfx_voice_emperor.wav", () => {
    const b = makeBuf(0.48);
    addTone(b, 0.0, 0.28, 165, 220, 0.78, "sine", 4.2);
    addTone(b, 0.06, 0.36, 329.63, 440, 0.58, "koto", 3.6);
    addTone(b, 0.14, 0.32, 659.25, 783.99, 0.35, "koto", 4.0);
    return b;
  }],

  // === ADAPTIVE LOOPING BACKGROUND MUSIC TRACKS (4 SEAMLESS STUDIO LOOPS) ===
  ["bgm_lobby_kyoto.wav", () => {
    // 8-second warm serene Kyoto pentatonic koto + soft marimba groove (90 BPM, 12 beats)
    const b = makeBuf(8.0);
    const melody = [
      [0.0, 523.25], [0.5, 659.25], [1.0, 783.99], [1.5, 659.25],
      [2.0, 880.0],  [2.5, 783.99], [3.0, 659.25], [3.5, 587.33],
      [4.0, 523.25], [4.5, 587.33], [5.0, 659.25], [5.5, 783.99],
      [6.0, 1046.5], [6.5, 880.0],  [7.0, 783.99], [7.5, 659.25]
    ];
    for (const [t, f] of melody) {
      addTone(b, t, 0.58, f, f, 0.22, "koto", 4.2);
      if (t % 1.0 === 0) addTone(b, t, 0.9, f * 0.25, f * 0.25, 0.18, "sine", 2.8);
    }
    return b;
  }],
  ["bgm_saga_focus.wav", () => {
    // 8-second cozy stress-free bamboo/kalimba focus loop (offline Saga zen vibe)
    const b = makeBuf(8.0);
    const notes = [
      [0.0, 440.0], [0.66, 523.25], [1.33, 659.25], [2.0, 587.33],
      [2.66, 523.25], [3.33, 440.0], [4.0, 392.0], [4.66, 523.25],
      [5.33, 587.33], [6.0, 659.25], [6.66, 587.33], [7.33, 523.25]
    ];
    for (const [t, f] of notes) {
      addTone(b, t, 0.62, f, f, 0.20, "wood", 4.6);
      addTone(b, t, 0.72, f * 0.5, f * 0.5, 0.14, "sine", 3.4);
    }
    return b;
  }],
  ["bgm_duel_live.wav", () => {
    // 6-second energetic rhythmic 1v1 PvP focus pulse (120 BPM)
    const b = makeBuf(6.0);
    const riff = [523.25, 659.25, 783.99, 659.25, 587.33, 783.99, 880.0, 783.99, 659.25, 783.99, 1046.5, 880.0];
    for (let i = 0; i < 12; i++) {
      const t = i * 0.5;
      addTone(b, t, 0.34, riff[i], riff[i], 0.24, "koto", 5.8);
      addTone(b, t, 0.22, 130.8, 98.0, 0.26, "sine", 7.5);
      addNoiseBurst(b, t + 0.25, 0.04, 0.14, 0.55, 16);
    }
    return b;
  }],
  ["bgm_duel_climax.wav", () => {
    // 4-second high-adrenaline Final-20s / 70%+ climax percussion & octave koto layer
    const b = makeBuf(4.0);
    const riff = [659.25, 783.99, 1046.5, 987.77, 880.0, 1046.5, 1318.5, 1046.5, 783.99, 880.0, 1046.5, 1318.5, 1174.66, 1046.5, 987.77, 880.0];
    for (let i = 0; i < 16; i++) {
      const t = i * 0.25;
      addTone(b, t, 0.22, riff[i], riff[i], 0.28, "koto", 6.2);
      if (i % 2 === 0) addTone(b, t, 0.18, 164.8, 82.4, 0.34, "sine", 8.0);
      addNoiseBurst(b, t + 0.125, 0.035, 0.18, 0.62, 18);
    }
    return b;
  }]
];

let totalBytes = 0;
for (const [name, gen] of specs) {
  totalBytes += writeWav(name, gen());
}
console.log(`[sfx] Synthesized ${specs.length} tactile audio cues into ${OUT_DIR} (${(totalBytes / 1024).toFixed(1)} KB total)`);
