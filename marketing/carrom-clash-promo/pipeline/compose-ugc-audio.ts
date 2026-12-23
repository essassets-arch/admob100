import * as fs from "node:fs";
import * as path from "node:path";
import { AUDIO_DIR, FFMPEG_BIN, FFPROBE_BIN, PUBLIC_DIR, QA_DIR, runCommand } from "./common.ts";
import type { UgcTimelineManifest } from "./build-ugc-timeline.ts";

/**
 * Generates an uplifting 122 BPM modern mobile club groove WAV procedurally (clean kick, crisp
 * offbeat hi-hat, warm Rhodes triad chord stab, muted sub-bass pulse) carved around 300Hz-3.2kHz
 * so the creator's human voice cuts cleanly through without mud, plus a crisp 0.20s pre-CTA
 * silence drop right before the Store Endcard impact.
 */
function generateClubGrooveWav(outPath: string, totalDurSec: number, cutoutStartSec: number, cutoutEndSec: number): void {
  const sr = 48000;
  const totalSamples = Math.round(totalDurSec * sr);
  const left = new Float32Array(totalSamples);
  const right = new Float32Array(totalSamples);

  const bpm = 122;
  const beatSec = 60 / bpm;
  const sixteenthSec = beatSec / 4;

  // Dm7 - Bbmaj7 - Fmaj7 - Cadd9 warm modern club progression
  const chords = [
    [146.83, 220.0, 261.63, 329.63], // Dm9 root/voicing
    [116.54, 174.61, 220.0, 293.66], // Bbmaj7
    [174.61, 261.63, 329.63, 392.0], // Fmaj9
    [130.81, 196.0, 246.94, 293.66], // Cmaj7/9
  ];
  const bassRoots = [73.42, 58.27, 87.31, 65.41]; // D2, Bb1, F2, C2

  let noiseSeed = 1337;
  const rand = () => {
    noiseSeed = (noiseSeed * 1664525 + 1013904223) >>> 0;
    return (noiseSeed / 4294967296) * 2 - 1;
  };

  for (let i = 0; i < totalSamples; i++) {
    const t = i / sr;

    // Pre-CTA dramatic 0.20s drop-out before final endcard hit
    if (t >= cutoutStartSec && t < cutoutEndSec) {
      continue;
    }

    const bar = Math.floor(t / (beatSec * 4));
    const chord = chords[bar % chords.length];
    const bassFreq = bassRoots[bar % bassRoots.length];
    const beatPos = (t % beatSec) / beatSec;
    const stepIdx = Math.floor(t / sixteenthSec);
    const stepPhase = (t % sixteenthSec) / sixteenthSec;
    const stepInBar = stepIdx % 16;

    // Subtle energy boost on the final Endcard (18.42s .. 22.00s)
    const isEndcard = t >= cutoutEndSec;
    const energy = isEndcard ? 1.28 : t < 4.18 ? 0.82 : 1.0;

    // 1. Tight four-on-the-floor kick
    let kick = 0;
    if (beatPos < 0.24) {
      const kEnv = Math.exp(-beatPos * 26);
      const kPitch = 46 + 98 * Math.exp(-beatPos * 42);
      kick = Math.sin(2 * Math.PI * kPitch * (beatPos * beatSec)) * kEnv * 0.44;
    }

    // 2. Warm sub-bass offbeat bounce
    let bass = 0;
    if (stepInBar === 2 || stepInBar === 6 || stepInBar === 10 || stepInBar === 14 || stepInBar === 12) {
      const bEnv = Math.exp(-stepPhase * 4.5);
      bass = (Math.sin(2 * Math.PI * bassFreq * t) + 0.25 * Math.sin(4 * Math.PI * bassFreq * t)) * bEnv * 0.24;
    }

    // 3. Soft warm plucked Rhodes-style chord stab (syncopated on steps 0, 3, 6, 10, 14)
    let pad = 0;
    if (stepInBar === 0 || stepInBar === 3 || stepInBar === 6 || stepInBar === 10 || stepInBar === 14) {
      const pEnv = Math.exp(-stepPhase * 5.2);
      for (let c = 0; c < chord.length; c++) {
        pad += Math.sin(2 * Math.PI * chord[c] * t) * 0.055;
      }
      pad *= pEnv;
    }

    // 4. Crisp offbeat hi-hat sparkle & gentle clap on beat 2 & 4
    let hat = 0;
    if (stepInBar % 4 === 2) {
      hat = rand() * Math.exp(-stepPhase * 28) * 0.095;
    } else if (stepInBar % 2 === 1) {
      hat = rand() * Math.exp(-stepPhase * 40) * 0.045;
    }
    let clap = 0;
    if ((stepInBar === 4 || stepInBar === 12) && stepPhase < 0.8) {
      clap = rand() * Math.exp(-stepPhase * 16) * 0.14;
    }

    // Gentle intro ramp + outro fade
    const fadeIn = Math.min(1, t / 0.28);
    const fadeOut = Math.min(1, Math.max(0, (totalDurSec - t) / 0.75));
    const gain = energy * fadeIn * fadeOut;

    const monoCore = (kick + bass + clap) * gain;
    left[i] = Math.max(-0.95, Math.min(0.95, monoCore + pad * 1.05 * gain + hat * 0.82 * gain));
    right[i] = Math.max(-0.95, Math.min(0.95, monoCore + pad * 0.95 * gain + hat * 1.18 * gain));
  }

  // Subtle room-tone floor (-48dB pink-ish noise so zero digital dead-silence exists)
  for (let i = 0; i < totalSamples; i++) {
    const rt = rand() * 0.0022;
    left[i] += rt;
    right[i] += rt * 0.9;
  }

  // Encode stereo 16-bit PCM WAV
  const dataBytes = totalSamples * 4;
  const buf = Buffer.alloc(44 + dataBytes);
  buf.write("RIFF", 0);
  buf.writeUInt32LE(36 + dataBytes, 4);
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
  buf.writeUInt32LE(dataBytes, 40);

  for (let i = 0; i < totalSamples; i++) {
    buf.writeInt16LE(Math.round(Math.max(-1, Math.min(1, left[i])) * 32767), 44 + i * 4);
    buf.writeInt16LE(Math.round(Math.max(-1, Math.min(1, right[i])) * 32767), 44 + i * 4 + 2);
  }
  fs.writeFileSync(outPath, buf);
}

interface SfxCue {
  file: string;
  atSec: number;
  vol: number;
}

async function main(): Promise<void> {
  const timelinePath = path.join(QA_DIR, "ugc9x16", "timeline.json");
  if (!fs.existsSync(timelinePath)) throw new Error(`Missing timeline: ${timelinePath}`);
  const timeline = JSON.parse(fs.readFileSync(timelinePath, "utf8")) as UgcTimelineManifest;

  const voiceMaster = path.join(PUBLIC_DIR, timeline.voiceMasterFile);
  if (!fs.existsSync(voiceMaster)) throw new Error(`Missing voice master: ${voiceMaster}`);

  const totalDur = timeline.totalDurationSec;
  const cutoutEnd = timeline.endcardStartSec;
  const cutoutStart = Number((cutoutEnd - 0.2).toFixed(3));

  const rawGrooveWav = path.join(QA_DIR, "ugc9x16", "_ugc_club_groove_raw.wav");
  generateClubGrooveWav(rawGrooveWav, totalDur, cutoutStart, cutoutEnd);

  // Sidechain-duck the groove tightly underneath human voice (-17dB music bed)
  const duckedGrooveWav = path.join(QA_DIR, "ugc9x16", "_ugc_club_groove_ducked.wav");
  await runCommand(FFMPEG_BIN, [
    "-y",
    "-i",
    rawGrooveWav,
    "-i",
    voiceMaster,
    "-filter_complex",
    "[0:a]volume=0.34,equalizer=f=1200:width_type=o:width=1.8:g=-3.0[bed];[1:a]asplit=2[sc][v_unused];[bed][sc]sidechaincompress=threshold=0.015:ratio=6.0:attack=12:release=220[ducked];[v_unused]anullsink",
    "-map",
    "[ducked]",
    "-ar",
    "48000",
    "-ac",
    "2",
    duckedGrooveWav,
  ]);

  // Frame-synced tactile Carrom Club Foley & retention SFX cues
  const cues: SfxCue[] = [
    { file: "sfx_ui_wood_tap.wav", atSec: 0.08, vol: 0.22 },
    { file: "sfx_whoosh_gen.wav", atSec: 2.66, vol: 0.24 },
    { file: "sfx_whoosh_gen.wav", atSec: 4.14, vol: 0.34 },
    { file: "sfx_ui_wood_tap.wav", atSec: 5.15, vol: 0.28 },
    { file: "sfx_coin_fly_clink.wav", atSec: 5.5, vol: 0.28 },
    { file: "sfx_whoosh_gen.wav", atSec: 7.18, vol: 0.38 },
    { file: "sfx_striker_flick.wav", atSec: 7.45, vol: 0.42 },
    { file: "sfx_clack_hard.wav", atSec: 7.66, vol: 0.45 },
    { file: "sfx_sub_boom_gen.wav", atSec: 7.68, vol: 0.28 },
    { file: "sfx_striker_flick.wav", atSec: 8.82, vol: 0.35 },
    { file: "sfx_clack_mid.wav", atSec: 9.02, vol: 0.38 },
    { file: "sfx_queen_santoor.wav", atSec: 9.18, vol: 0.36 },
    { file: "sfx_pocket_drop_1.wav", atSec: 9.26, vol: 0.42 },
    { file: "sfx_striker_flick.wav", atSec: 10.12, vol: 0.32 },
    { file: "sfx_pocket_drop_2.wav", atSec: 10.42, vol: 0.42 },
    { file: "sfx_coin_fly_clink.wav", atSec: 10.56, vol: 0.32 },
    { file: "sfx_whoosh_gen.wav", atSec: 10.86, vol: 0.3 },
    { file: "sfx_coin_fly_clink.wav", atSec: 11.45, vol: 0.32 },
    { file: "sfx_whoosh_gen.wav", atSec: 12.3, vol: 0.26 },
    { file: "sfx_ui_wood_tap.wav", atSec: 12.6, vol: 0.36 },
    { file: "sfx_aim_tick.wav", atSec: 13.65, vol: 0.25 },
    { file: "sfx_aim_tick.wav", atSec: 13.86, vol: 0.25 },
    { file: "sfx_striker_flick.wav", atSec: 14.12, vol: 0.4 },
    { file: "sfx_pocket_drop_1.wav", atSec: 14.48, vol: 0.44 },
    { file: "sfx_victory_club.wav", atSec: 14.88, vol: 0.34 },
    { file: "sfx_whoosh_gen.wav", atSec: 15.94, vol: 0.28 },
    { file: "sfx_sub_boom_gen.wav", atSec: 18.42, vol: 0.56 },
    { file: "sfx_victory_club.wav", atSec: 18.44, vol: 0.52 },
    { file: "sfx_coin_fly_clink.wav", atSec: 18.92, vol: 0.36 },
  ];

  const sfxDir = path.join(AUDIO_DIR, "sfx");
  const args: string[] = ["-y", "-i", voiceMaster, "-i", duckedGrooveWav];
  const filterParts: string[] = [
    `[0:a]volume=1.08,apad=whole_dur=${totalDur}[v]`,
    `[1:a]apad=whole_dur=${totalDur}[m]`,
  ];
  const mixLabels = ["[v]", "[m]"];

  cues.forEach((cue, i) => {
    const sfxPath = path.join(sfxDir, cue.file);
    if (!fs.existsSync(sfxPath)) throw new Error(`Missing SFX asset: ${sfxPath}`);
    args.push("-i", sfxPath);
    const inIdx = i + 2;
    const ms = Math.max(0, Math.round(cue.atSec * 1000));
    const lbl = `s${i}`;
    filterParts.push(`[${inIdx}:a]volume=${cue.vol},adelay=${ms}|${ms},apad=whole_dur=${totalDur}[${lbl}]`);
    mixLabels.push(`[${lbl}]`);
  });

  const outMix = path.join(PUBLIC_DIR, timeline.audioMixFile);
  filterParts.push(
    `${mixLabels.join("")}amix=inputs=${mixLabels.length}:duration=first:normalize=0,afade=t=out:st=${(totalDur - 0.5).toFixed(2)}:d=0.5[out]`
  );

  await runCommand(FFMPEG_BIN, [
    ...args,
    "-filter_complex",
    filterParts.join(";"),
    "-map",
    "[out]",
    "-ar",
    "48000",
    "-ac",
    "2",
    outMix,
  ]);

  const { stdout: durOut } = await runCommand(FFPROBE_BIN, [
    "-v",
    "error",
    "-show_entries",
    "format=duration",
    "-of",
    "default=noprint_wrappers=1:nokey=1",
    outMix,
  ]);

  console.log(`Built 4-track UGC Audio Mix -> ${outMix} (${parseFloat(durOut.trim()).toFixed(3)}s)`);
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
