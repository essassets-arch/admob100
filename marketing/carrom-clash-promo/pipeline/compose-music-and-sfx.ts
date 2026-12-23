import * as fs from "node:fs";
import * as path from "node:path";
import { AUDIO_DIR, FFMPEG_BIN, getLangPaths, parseLangArg, PUBLIC_DIR, runCommand, TimelineManifest } from "./common.ts";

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
 * Generates clean filtered noise whoosh transition sweeps in stereo WAV.
 */
function synthesizeWhooshWav(filePath: string, durationSec = 0.28): void {
  const sr = 48000;
  const n = Math.floor(durationSec * sr);
  const left = new Float32Array(n);
  const right = new Float32Array(n);
  let lpL = 0;
  let lpR = 0;
  for (let i = 0; i < n; i++) {
    const u = i / n;
    const env = Math.sin(Math.PI * u) * Math.pow(1 - u, 0.45);
    const cutoff = 0.04 + 0.26 * Math.sin(Math.PI * u);
    const w1 = (Math.random() * 2 - 1) * 0.65;
    const w2 = (Math.random() * 2 - 1) * 0.65;
    lpL += cutoff * (w1 - lpL);
    lpR += cutoff * (w2 - lpR);
    left[i] = lpL * env * 0.55;
    right[i] = lpR * env * 0.55;
  }
  writeStereoWav(filePath, sr, left, right);
}

/**
 * Synthesizes an upbeat royal club percussion & subtle marimba/santoor chord groove
 * matching Carrom Clash's club lounge atmosphere (~120 BPM, instrumental, zero vocals).
 */
function synthesizeClubGroove(outPath: string, durationSec: number, preCtaDropStart: number): void {
  const sr = 48000;
  const n = Math.ceil((durationSec + 0.5) * sr);
  const left = new Float32Array(n);
  const right = new Float32Array(n);

  const bpm = 120;
  const beatDur = 60 / bpm; // 0.50s
  const stepDur = beatDur / 4; // 0.125s 16th note
  const totalSteps = Math.ceil((durationSec + 0.5) / stepDur);

  // Clean uplifting progression: Dm9 -> Bbmaj7 -> Fmaj7 -> C6
  const chords = [
    [50, 57, 60, 64],
    [46, 53, 57, 62],
    [53, 57, 60, 64],
    [48, 55, 60, 64],
  ];
  const bassNotes = [38, 34, 41, 36];
  const pluckScale = [62, 65, 69, 72, 74, 77];

  for (let i = 0; i < n; i++) {
    const t = i / sr;
    const barIdx = Math.floor(t / (beatDur * 4)) % chords.length;
    const beatInBar = (t % (beatDur * 4)) / beatDur;
    const stepPos = (t % stepDur) / stepDur;

    // Warm electric Rhodes + Santoor pad shimmer
    let chordSampleL = 0;
    let chordSampleR = 0;
    const chord = chords[barIdx];
    const barPhase = (t % (beatDur * 4)) / (beatDur * 4);
    const padEnv = Math.min(1, barPhase * 12) * Math.exp(-barPhase * 1.3);
    for (let c = 0; c < chord.length; c++) {
      const hz = midiToHz(chord[c]);
      const fund = Math.sin(2 * Math.PI * hz * t) + 0.25 * Math.sin(4 * Math.PI * hz * t);
      const pan = 0.5 + (c - 1.5) * 0.12;
      chordSampleL += fund * padEnv * 0.08 * (1 - pan);
      chordSampleR += fund * padEnv * 0.08 * pan;
    }

    // Tight sub-bass pulse ducked on kicks
    const kickBeat = t % beatDur;
    const kickDuck = Math.min(1, kickBeat / 0.12);
    const bassHz = midiToHz(bassNotes[barIdx]);
    const bass = Math.sin(2 * Math.PI * bassHz * t) * kickDuck * 0.24;

    // Soft tight kick every quarter note
    let kick = 0;
    if (kickBeat < 0.14) {
      const f = 52 + 88 * Math.exp(-kickBeat * 38);
      kick = Math.sin(2 * Math.PI * f * kickBeat) * Math.exp(-kickBeat * 22) * 0.36;
    }

    // Crisp rimshot/clack groove on beats 2 & 4 (matching wooden carrom aesthetic!)
    let rim = 0;
    const rimDist = Math.min(Math.abs(beatInBar - 1), Math.abs(beatInBar - 3));
    if (rimDist < 0.09) {
      const rt = rimDist * beatDur;
      const noise = (Math.sin(t * 9811) + Math.cos(t * 14321)) * 0.5;
      rim = (Math.sin(2 * Math.PI * 820 * rt) * 0.7 + noise * 0.3) * Math.exp(-rt * 55) * 0.22;
    }

    // Subtle 16th hi-hat / tabla shaker
    const shake = ((Math.sin(i * 12.9898) * 43758.5453) % 1) * Math.exp(-stepPos * 9) * 0.055;

    // Melodic marimba/santoor pluck arpeggio on 8th steps
    let pluck = 0;
    const eighthIdx = Math.floor(t / (beatDur * 0.5));
    const eighthPhase = t % (beatDur * 0.5);
    if (eighthPhase < 0.22 && eighthIdx % 3 !== 2) {
      const pHz = midiToHz(pluckScale[(eighthIdx + barIdx) % pluckScale.length]);
      pluck =
        (Math.sin(2 * Math.PI * pHz * eighthPhase) + 0.35 * Math.sin(2 * Math.PI * pHz * 2 * eighthPhase)) *
        Math.exp(-eighthPhase * 16) *
        0.13;
    }

    // Manual 11: Brief dramatic dropout right before Download CTA
    let ctaDrop = 1.0;
    if (t >= preCtaDropStart && t < preCtaDropStart + 0.26) {
      ctaDrop = 0.08;
    }

    // Gentle opening/closing fade
    const fadeIn = Math.min(1, t / 0.08);
    const fadeOut = t > durationSec - 0.55 ? Math.max(0, (durationSec - t) / 0.55) : 1;

    left[i] = (chordSampleL + bass + kick + rim + shake + pluck * 1.05) * ctaDrop * fadeIn * fadeOut;
    right[i] = (chordSampleR + bass + kick + rim + shake + pluck * 0.95) * ctaDrop * fadeIn * fadeOut;
  }
  // Silence unused totalSteps warning cleanly
  void totalSteps;
  writeStereoWav(outPath, sr, left, right);
}

interface SfxEvent {
  file: string;
  atMs: number;
  volume: number;
}

async function main(): Promise<void> {
  const lang = parseLangArg();
  const paths = getLangPaths(lang);
  if (!fs.existsSync(paths.timelinePath)) {
    throw new Error(`Run align:captions first (${paths.timelinePath} missing).`);
  }
  const timeline = JSON.parse(fs.readFileSync(paths.timelinePath, "utf8")) as TimelineManifest;
  const beatMap = new Map(timeline.beats.map((b) => [b.id, b]));

  const sfxDir = path.join(AUDIO_DIR, "sfx");
  const whooshPath = path.join(sfxDir, "sfx_whoosh_gen.wav");
  synthesizeWhooshWav(whooshPath, 0.26);

  const rawGroovePath = path.join(AUDIO_DIR, `_raw_club_groove_${lang}.wav`);
  const ctaBeat = beatMap.get("cta-store");
  const preCtaDropStart = ctaBeat ? Math.max(0, ctaBeat.startSec - 0.14) : timeline.totalDurationSec - 3.6;
  synthesizeClubGroove(rawGroovePath, timeline.totalDurationSec, preCtaDropStart);

  // Build sidechain-ducked BGM stem against delayed voiceover
  const duckedBgmPath = path.join(AUDIO_DIR, `_ducked_club_bgm_${lang}.wav`);
  const voPath = path.join(PUBLIC_DIR, paths.voRel);
  await runCommand(FFMPEG_BIN, [
    "-y",
    "-i",
    rawGroovePath,
    "-i",
    voPath,
    "-filter_complex",
    "[1:a]adelay=300|300,apad[vo];[0:a]volume=0.52[bgm];[bgm][vo]sidechaincompress=threshold=0.018:ratio=5.5:attack=12:release=190:makeup=1[ducked]",
    "-map",
    "[ducked]",
    "-t",
    timeline.totalDurationSec.toFixed(3),
    "-ar",
    "48000",
    "-ac",
    "2",
    "-c:a",
    "pcm_s16le",
    duckedBgmPath,
  ]);

  // Real Carrom Clash Studio WAV cues mapped frame-precisely onto gameplay beats
  const b1 = beatMap.get("hook-break")!;
  const b2 = beatMap.get("how-aim-queen")!;
  const b3 = beatMap.get("modes-tour")!;
  const b4 = beatMap.get("rewards-victory")!;
  const b5 = beatMap.get("cta-store")!;

  const sfxEvents: SfxEvent[] = [
    // Beat 1: Countdown tick -> thunderous Break shot & double drop
    { file: "sfx_whoosh_gen.wav", atMs: 0, volume: 0.48 },
    { file: "sfx_aim_tick.wav", atMs: 90, volume: 0.35 },
    { file: "sfx_striker_flick.wav", atMs: 180, volume: 0.72 },
    { file: "sfx_clack_hard.wav", atMs: 240, volume: 0.80 },
    { file: "sfx_pocket_drop_1.wav", atMs: Math.round(b1.durationSec * 320), volume: 0.55 },
    // Beat 2: Striker slide -> Queen shot + santoor + white cover (scaled cleanly with clip playbackRate!)
    { file: "sfx_whoosh_gen.wav", atMs: Math.round(b2.startSec * 1000), volume: 0.38 },
    { file: "sfx_powder_slide.wav", atMs: Math.round((b2.startSec + b2.durationSec * 0.06) * 1000), volume: 0.42 },
    { file: "sfx_striker_flick.wav", atMs: Math.round((b2.startSec + b2.durationSec * 0.28) * 1000), volume: 0.62 },
    { file: "sfx_queen_santoor.wav", atMs: Math.round((b2.startSec + b2.durationSec * 0.36) * 1000), volume: 0.52 },
    { file: "sfx_clack_mid.wav", atMs: Math.round((b2.startSec + b2.durationSec * 0.66) * 1000), volume: 0.58 },
    { file: "sfx_pocket_drop_2.wav", atMs: Math.round((b2.startSec + b2.durationSec * 0.74) * 1000), volume: 0.52 },
    // Beat 3: Modes tour taps (World Club Tour -> VS Computer -> Trick Shots)
    { file: "sfx_whoosh_gen.wav", atMs: Math.round(b3.startSec * 1000), volume: 0.42 },
    { file: "sfx_ui_wood_tap.wav", atMs: Math.round((b3.startSec + b3.durationSec * 0.20) * 1000), volume: 0.52 },
    { file: "sfx_ui_wood_tap.wav", atMs: Math.round((b3.startSec + b3.durationSec * 0.45) * 1000), volume: 0.52 },
    { file: "sfx_ui_wood_tap.wav", atMs: Math.round((b3.startSec + b3.durationSec * 0.85) * 1000), volume: 0.52 },
    // Beat 4: Lucky Wheel ticks -> Armory open -> Victory Coin Fly
    { file: "sfx_whoosh_gen.wav", atMs: Math.round(b4.startSec * 1000), volume: 0.40 },
    { file: "sfx_wheel_tick.wav", atMs: Math.round((b4.startSec + b4.durationSec * 0.08) * 1000), volume: 0.45 },
    { file: "sfx_wheel_tick.wav", atMs: Math.round((b4.startSec + b4.durationSec * 0.14) * 1000), volume: 0.42 },
    { file: "sfx_kitbox_open.wav", atMs: Math.round((b4.startSec + b4.durationSec * 0.30) * 1000), volume: 0.48 },
    { file: "sfx_coin_fly_clink.wav", atMs: Math.round((b4.startSec + b4.durationSec * 0.68) * 1000), volume: 0.55 },
    { file: "sfx_victory_club.wav", atMs: Math.round((b4.startSec + b4.durationSec * 0.74) * 1000), volume: 0.46 },
    // Beat 5: CTA resolve chime
    { file: "sfx_whoosh_gen.wav", atMs: Math.round(b5.startSec * 1000), volume: 0.40 },
    { file: "sfx_coin_fly_clink.wav", atMs: Math.round((b5.endSec - 0.85) * 1000), volume: 0.48 },
  ].filter((e) => e.atMs >= 0 && e.atMs < Math.floor((timeline.totalDurationSec - 0.15) * 1000));

  const inputs: string[] = ["-y", "-i", duckedBgmPath];
  const filterParts: string[] = [`[0:a]aresample=48000,aformat=channel_layouts=stereo[a0]`];
  const mixInputs: string[] = ["[a0]"];
  let nextInputIdx = 1;

  for (const ev of sfxEvents) {
    const f = path.join(sfxDir, ev.file);
    if (!fs.existsSync(f)) {
      console.warn(`  [SFX missing skipped] ${f}`);
      continue;
    }
    const inIdx = nextInputIdx++;
    inputs.push("-i", f);
    const label = `[s${inIdx}]`;
    filterParts.push(
      `[${inIdx}:a]aresample=48000,aformat=channel_layouts=stereo,volume=${ev.volume.toFixed(2)},adelay=${ev.atMs}|${ev.atMs}${label}`
    );
    mixInputs.push(label);
  }

  const outMix = path.join(PUBLIC_DIR, paths.bedRel);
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
    timeline.totalDurationSec.toFixed(3),
    "-ar",
    "48000",
    "-ac",
    "2",
    "-c:a",
    "pcm_s16le",
    outMix,
  ]);

  if (fs.existsSync(rawGroovePath)) fs.unlinkSync(rawGroovePath);
  if (fs.existsSync(duckedBgmPath)) fs.unlinkSync(duckedBgmPath);

  console.log(`Mixed beat + ${sfxEvents.length} real Carrom SFX cues -> ${outMix}`);
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
