import * as fs from "node:fs";
import * as path from "node:path";
import { AUDIO_DIR, FFMPEG_BIN, PUBLIC_DIR, runCommand } from "./common.ts";

function midiToHz(midi: number): number {
  return 440 * Math.pow(2, (midi - 69) / 12);
}

function writeStereoWav(filePath: string, sr: number, left: Float32Array, right: Float32Array): void {
  const n = left.length;
  const buf = Buffer.alloc(44 + n * 4);
  buf.write("RIFF", 0);
  buf.writeUInt32LE(36 + n * 4, 4);
  buf.write("WAVE", 8);
  buf.write("fmt ", 12);
  buf.writeUInt32LE(16, 16);
  buf.writeUInt16LE(1, 20);
  buf.writeUInt16LE(2, 22);
  buf.writeUInt32LE(sr, 24);
  buf.writeUInt32LE(sr * 4, 28);
  buf.writeUInt16LE(4, 32);
  buf.writeUInt16LE(16, 34);
  buf.write("data", 36);
  buf.writeUInt32LE(n * 4, 40);
  let off = 44;
  for (let i = 0; i < n; i++) {
    const l = Math.max(-1, Math.min(1, left[i]));
    const r = Math.max(-1, Math.min(1, right[i]));
    buf.writeInt16LE(Math.round(l * 32767), off);
    buf.writeInt16LE(Math.round(r * 32767), off + 2);
    off += 4;
  }
  fs.writeFileSync(filePath, buf);
}

/**
 * Generates deep sub-bass cinema impact boom WAV for beat drops (no voiceover competition).
 */
function synthesizeSubBoomWav(filePath: string, durationSec = 0.65): void {
  const sr = 48000;
  const n = Math.floor(durationSec * sr);
  const left = new Float32Array(n);
  const right = new Float32Array(n);
  for (let i = 0; i < n; i++) {
    const t = i / sr;
    const freq = 44 + 92 * Math.exp(-t * 16);
    const body = Math.sin(2 * Math.PI * freq * t) * Math.exp(-t * 4.8);
    const click = (Math.sin(t * 1800) * 0.25) * Math.exp(-t * 55);
    const s = (body + click) * 0.85;
    left[i] = s;
    right[i] = s;
  }
  writeStereoWav(filePath, sr, left, right);
}

/**
 * Synthesizes an evolving 52-second 122 BPM Royal Club Commercial Soundtrack (Zero Voiceover).
 * Includes tension opening, full percussive drop at 0.95s, dramatic vacuum dropouts before Beats 3 & 8,
 * and rich harmonic progression (Dm9 -> Bbmaj7 -> Fmaj7 -> C6).
 */
function synthesizeTrailerScore(outPath: string, durationSec = 52.0): void {
  const sr = 48000;
  const n = Math.ceil(durationSec * sr);
  const left = new Float32Array(n);
  const right = new Float32Array(n);

  const bpm = 122;
  const beatDur = 60 / bpm; // ~0.4918s
  const stepDur = beatDur / 4;

  const chords = [
    [50, 57, 60, 64], // Dm9
    [46, 53, 57, 62], // Bbmaj7
    [53, 57, 60, 64], // Fmaj7
    [48, 55, 60, 64], // C6
  ];
  const bassNotes = [38, 34, 41, 36];
  const melodyA = [62, 65, 69, 72, 74, 69, 72, 77];
  const melodyB = [74, 72, 69, 65, 67, 69, 72, 76];

  for (let i = 0; i < n; i++) {
    const t = i / sr;
    const barIdx = Math.floor(t / (beatDur * 4)) % chords.length;
    const beatInBar = (t % (beatDur * 4)) / beatDur;
    const stepPos = (t % stepDur) / stepDur;

    // Section energy orchestration across 52s:
    // 0.00-0.95s: tension opening riser before Break Impact
    // 0.95-11.00s: crisp driving groove (Kick + Rim + Bass + Pad)
    // 11.00-11.22s: TOTAL DROPOUT #1 (before Zero Pay-to-Win Armory slam)
    // 11.22-24.50s: rhythmic build + santoor arpeggios
    // 24.50-45.56s: peak club anthem (full shaker + upper melody octave + warm chord sustain)
    // 45.56-45.80s: TOTAL DROPOUT #2 (before Grand Finale)
    // 45.80-52.00s: triumphant warm sustain finale fading cleanly at 51.3s..52.0s
    const isTensionIntro = t < 0.95;
    const isDrop1 = t >= 11.00 && t < 11.22;
    const isDrop2 = t >= 45.56 && t < 45.80;
    const peakDrive = t >= 17.50 && t < 45.56 ? 1.0 : 0.78;
    const outroSustain = t >= 45.80;

    // Warm Pad / Keys shimmer
    let chordL = 0;
    let chordR = 0;
    const chord = chords[barIdx];
    const barPhase = (t % (beatDur * 4)) / (beatDur * 4);
    const padEnv = Math.min(1, barPhase * 10) * Math.exp(-barPhase * (outroSustain ? 0.85 : 1.25));
    for (let c = 0; c < chord.length; c++) {
      const hz = midiToHz(chord[c]);
      const fund = Math.sin(2 * Math.PI * hz * t) + 0.28 * Math.sin(4 * Math.PI * hz * t);
      const pan = 0.5 + (c - 1.5) * 0.14;
      chordL += fund * padEnv * 0.12 * (1 - pan);
      chordR += fund * padEnv * 0.12 * pan;
    }

    // Pumping sub-bass
    const kickBeat = t % beatDur;
    const kickDuck = Math.min(1, kickBeat / 0.11);
    const bassHz = midiToHz(bassNotes[barIdx]);
    const bassWeight = isTensionIntro ? 0.08 : outroSustain ? 0.26 : 0.34;
    const bass =
      (Math.sin(2 * Math.PI * bassHz * t) * 0.82 + Math.sin(4 * Math.PI * bassHz * t) * 0.18) *
      kickDuck *
      bassWeight;

    // Punchy Club Kick
    let kick = 0;
    if (!isTensionIntro && !outroSustain && kickBeat < 0.15) {
      const f = 50 + 96 * Math.exp(-kickBeat * 36);
      kick = Math.sin(2 * Math.PI * f * kickBeat) * Math.exp(-kickBeat * 20) * 0.44 * peakDrive;
    } else if (outroSustain && t < 50.0 && kickBeat < 0.15) {
      const f = 48 + 80 * Math.exp(-kickBeat * 36);
      kick = Math.sin(2 * Math.PI * f * kickBeat) * Math.exp(-kickBeat * 22) * 0.30;
    }

    // Crisp wooden rim / club clap on beats 2 & 4
    let rim = 0;
    if (!isTensionIntro) {
      const rimDist = Math.min(Math.abs(beatInBar - 1), Math.abs(beatInBar - 3));
      if (rimDist < 0.09) {
        const rt = rimDist * beatDur;
        const noise = (Math.sin(t * 9811) + Math.cos(t * 14321)) * 0.5;
        rim = (Math.sin(2 * Math.PI * 840 * rt) * 0.68 + noise * 0.32) * Math.exp(-rt * 52) * 0.28 * peakDrive;
      }
    }

    // 16th-note tabla/hi-hat shimmer
    const hatDrive = t >= 11.22 && !outroSustain ? 0.075 : 0.038;
    const hat = ((Math.sin(i * 12.9898) * 43758.5453) % 1) * Math.exp(-stepPos * 9) * hatDrive;

    // Melodic Santoor / Marimba Arpeggio
    let pluck = 0;
    const eighthIdx = Math.floor(t / (beatDur * 0.5));
    const eighthPhase = t % (beatDur * 0.5);
    const activeMel = t >= 24.50 ? melodyB : melodyA;
    if (eighthPhase < 0.24 && (t >= 4.20 || eighthIdx % 2 === 0)) {
      const pHz = midiToHz(activeMel[(eighthIdx + barIdx) % activeMel.length]);
      pluck =
        (Math.sin(2 * Math.PI * pHz * eighthPhase) +
          0.40 * Math.sin(2 * Math.PI * pHz * 2 * eighthPhase) +
          0.12 * Math.sin(2 * Math.PI * pHz * 3 * eighthPhase)) *
        Math.exp(-eighthPhase * 13) *
        0.18;
    }

    // Tension noise riser into 0.95s, 17.50s, and 45.80s
    let riser = 0;
    if (t >= 0.15 && t < 0.93) {
      const u = (t - 0.15) / 0.78;
      riser = ((Math.sin(i * 91.3) * 19.7) % 1) * u * u * 0.12;
    }

    const dropGate = isDrop1 || isDrop2 ? 0.0 : 1.0;
    const fadeIn = Math.min(1, t / 0.08);
    const fadeOut = t > durationSec - 0.85 ? Math.max(0, (durationSec - t) / 0.85) : 1;

    left[i] = (chordL + bass + kick + rim + hat + pluck * 1.06 + riser) * dropGate * fadeIn * fadeOut;
    right[i] = (chordR + bass + kick + rim + hat + pluck * 0.94 - riser * 0.6) * dropGate * fadeIn * fadeOut;
  }

  writeStereoWav(outPath, sr, left, right);
}

interface SfxEvent {
  file: string;
  atMs: number;
  volume: number;
}

async function main(): Promise<void> {
  const sfxDir = path.join(AUDIO_DIR, "sfx");
  const subBoomPath = path.join(sfxDir, "sfx_sub_boom_gen.wav");
  synthesizeSubBoomWav(subBoomPath, 0.65);

  const rawScorePath = path.join(AUDIO_DIR, "_raw_trailer16x9_score.wav");
  const durationSec = 52.0;
  synthesizeTrailerScore(rawScorePath, durationSec);

  // Frame-synced real Carrom Studio Foley cues across all 8 beats (ZERO spoken voice!)
  const sfxEvents: SfxEvent[] = [
    // Beat 1: Break shot hook (0.00 - 4.20s)
    { file: "sfx_whoosh_gen.wav", atMs: 10, volume: 0.50 },
    { file: "sfx_aim_tick.wav", atMs: 160, volume: 0.36 },
    { file: "sfx_aim_tick.wav", atMs: 420, volume: 0.42 },
    { file: "sfx_striker_flick.wav", atMs: 815, volume: 0.82 },
    { file: "sfx_clack_hard.wav", atMs: 945, volume: 0.92 },
    { file: "sfx_sub_boom_gen.wav", atMs: 945, volume: 0.72 },
    { file: "sfx_rail_cushion_hard.wav", atMs: 1350, volume: 0.56 },
    { file: "sfx_pocket_drop_1.wav", atMs: 1640, volume: 0.68 },
    { file: "sfx_clack_mid.wav", atMs: 2180, volume: 0.58 },
    { file: "sfx_pocket_drop_2.wav", atMs: 2820, volume: 0.62 },
    // Beat 2: Dubai Majlis Queen + White Cover (4.20 - 11.20s)
    { file: "sfx_whoosh_gen.wav", atMs: 4160, volume: 0.46 },
    { file: "sfx_powder_slide.wav", atMs: 4460, volume: 0.50 },
    { file: "sfx_aim_tick.wav", atMs: 5050, volume: 0.35 },
    { file: "sfx_striker_flick.wav", atMs: 5575, volume: 0.76 },
    { file: "sfx_clack_hard.wav", atMs: 5980, volume: 0.78 },
    { file: "sfx_queen_santoor.wav", atMs: 6260, volume: 0.78 },
    { file: "sfx_powder_slide.wav", atMs: 7920, volume: 0.46 },
    { file: "sfx_striker_flick.wav", atMs: 8700, volume: 0.76 },
    { file: "sfx_clack_mid.wav", atMs: 9100, volume: 0.72 },
    { file: "sfx_pocket_drop_1.wav", atMs: 9480, volume: 0.70 },
    // Beat 3: Zero Pay-to-Win Armory Slam after 0.22s silence dropout (11.20 - 17.50s)
    { file: "sfx_sub_boom_gen.wav", atMs: 11220, volume: 0.80 },
    { file: "sfx_kitbox_open.wav", atMs: 11240, volume: 0.62 },
    { file: "sfx_ui_wood_tap.wav", atMs: 14350, volume: 0.58 },
    { file: "sfx_whoosh_gen.wav", atMs: 14380, volume: 0.42 },
    // Beat 4: World Club Tour Mumbai -> Dubai (17.50 - 24.50s)
    { file: "sfx_whoosh_gen.wav", atMs: 17480, volume: 0.48 },
    { file: "sfx_ui_wood_tap.wav", atMs: 17560, volume: 0.58 },
    { file: "sfx_ui_wood_tap.wav", atMs: 18900, volume: 0.56 },
    { file: "sfx_ui_wood_tap.wav", atMs: 20400, volume: 0.56 },
    { file: "sfx_coin_fly_clink.wav", atMs: 21900, volume: 0.66 },
    // Beat 5: Online & Offline Dual Phone Showcase (24.50 - 32.00s)
    { file: "sfx_whoosh_gen.wav", atMs: 24480, volume: 0.48 },
    { file: "sfx_ui_wood_tap.wav", atMs: 25550, volume: 0.62 },
    { file: "sfx_kitbox_open.wav", atMs: 28850, volume: 0.52 },
    // Beat 6: 20 Trick Shots Solo (32.00 - 39.00s)
    { file: "sfx_whoosh_gen.wav", atMs: 31960, volume: 0.48 },
    { file: "sfx_aim_tick.wav", atMs: 32450, volume: 0.40 },
    { file: "sfx_striker_flick.wav", atMs: 33010, volume: 0.80 },
    { file: "sfx_clack_hard.wav", atMs: 33320, volume: 0.84 },
    { file: "sfx_pocket_drop_2.wav", atMs: 33620, volume: 0.74 },
    { file: "sfx_whoosh_gen.wav", atMs: 35780, volume: 0.46 },
    { file: "sfx_ui_wood_tap.wav", atMs: 36300, volume: 0.54 },
    // Beat 7: Social Chai, Lucky Wheel & Victory Crown (39.00 - 45.80s)
    { file: "sfx_whoosh_gen.wav", atMs: 38980, volume: 0.46 },
    { file: "sfx_ui_wood_tap.wav", atMs: 39220, volume: 0.54 },
    { file: "sfx_wheel_tick.wav", atMs: 41100, volume: 0.56 },
    { file: "sfx_wheel_tick.wav", atMs: 41320, volume: 0.52 },
    { file: "sfx_wheel_tick.wav", atMs: 41580, volume: 0.50 },
    { file: "sfx_wheel_tick.wav", atMs: 41900, volume: 0.48 },
    { file: "sfx_victory_club.wav", atMs: 43300, volume: 0.64 },
    { file: "sfx_coin_fly_clink.wav", atMs: 43450, volume: 0.68 },
    { file: "sfx_coin_fly_clink.wav", atMs: 44100, volume: 0.58 },
    // Beat 8: Grand Finale after 0.24s vacuum silence (45.80 - 52.00s)
    { file: "sfx_sub_boom_gen.wav", atMs: 45800, volume: 0.88 },
    { file: "sfx_queen_santoor.wav", atMs: 45860, volume: 0.62 },
    { file: "sfx_coin_fly_clink.wav", atMs: 49600, volume: 0.52 },
  ];

  const inputs: string[] = ["-y", "-i", rawScorePath];
  const filterParts: string[] = [`[0:a]aresample=48000,aformat=channel_layouts=stereo,volume=0.82[a0]`];
  const mixInputs: string[] = ["[a0]"];
  let idx = 1;

  for (const ev of sfxEvents) {
    const f = path.join(sfxDir, ev.file);
    if (!fs.existsSync(f)) {
      console.warn(`Missing SFX skipped: ${f}`);
      continue;
    }
    const inIdx = idx++;
    inputs.push("-i", f);
    const lbl = `[s${inIdx}]`;
    filterParts.push(
      `[${inIdx}:a]aresample=48000,aformat=channel_layouts=stereo,volume=${ev.volume.toFixed(2)},adelay=${ev.atMs}|${ev.atMs}${lbl}`
    );
    mixInputs.push(lbl);
  }

  const outMix = path.join(PUBLIC_DIR, "audio", "carrom_trailer_16x9_mix.wav");
  filterParts.push(
    `${mixInputs.join("")}amix=inputs=${mixInputs.length}:duration=first:dropout_transition=0:normalize=0,alimiter=limit=0.84:level=disabled:attack=2:release=40[mixed]`
  );

  await runCommand(FFMPEG_BIN, [
    ...inputs,
    "-filter_complex",
    filterParts.join(";"),
    "-map",
    "[mixed]",
    "-t",
    durationSec.toFixed(3),
    "-ar",
    "48000",
    "-ac",
    "2",
    "-c:a",
    "pcm_s16le",
    outMix,
  ]);

  if (fs.existsSync(rawScorePath)) fs.unlinkSync(rawScorePath);
  console.log(`Mixed 52.0s instrumental groove + ${sfxEvents.length} real Carrom SFX cues -> ${outMix}`);
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
