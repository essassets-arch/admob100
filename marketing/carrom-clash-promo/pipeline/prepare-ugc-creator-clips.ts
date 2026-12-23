import * as fs from "node:fs";
import * as path from "node:path";
import { AUDIO_DIR, FFMPEG_BIN, FFPROBE_BIN, PUBLIC_DIR, QA_DIR, ROOT_DIR, runCommand } from "./common.ts";

const RAW_VIDEO = path.join(ROOT_DIR, "raw_ai", "creator_ext_22s.mp4");
const RAW_WAV = path.join(ROOT_DIR, "raw_ai", "creator_ext_48k.wav");
const QA_SUB = path.join(QA_DIR, "ugc9x16");

async function runProbe(): Promise<void> {
  fs.mkdirSync(QA_SUB, { recursive: true });

  // 1. Test stutter cuts around "Only your cut angle win-wins" -> "Only your cut angle wins"
  await runCommand(FFMPEG_BIN, [
    "-y",
    "-i",
    RAW_WAV,
    "-filter_complex",
    "[0:a]atrim=8.00:9.035,asetpts=PTS-STARTPTS[a1];[0:a]atrim=9.295:10.50,asetpts=PTS-STARTPTS[a2];[a1][a2]acrossfade=d=0.018:c1=tri:c2=tri[out]",
    "-map",
    "[out]",
    path.join(QA_SUB, "test_cut_929.wav"),
  ]);

  await runCommand(FFMPEG_BIN, [
    "-y",
    "-i",
    RAW_WAV,
    "-filter_complex",
    "[0:a]atrim=8.00:9.035,asetpts=PTS-STARTPTS[b1];[0:a]atrim=9.315:10.50,asetpts=PTS-STARTPTS[b2];[b1][b2]acrossfade=d=0.015:c1=tri:c2=tri[out]",
    "-map",
    "[out]",
    path.join(QA_SUB, "test_cut_931.wav"),
  ]);

  // Also test keeping clean syllable onset 9.04 + 9.26
  await runCommand(FFMPEG_BIN, [
    "-y",
    "-i",
    RAW_WAV,
    "-filter_complex",
    "[0:a]atrim=8.00:9.025,asetpts=PTS-STARTPTS[c1];[0:a]atrim=9.255:10.50,asetpts=PTS-STARTPTS[c2];[c1][c2]acrossfade=d=0.020:c1=tri:c2=tri[out]",
    "-map",
    "[out]",
    path.join(QA_SUB, "test_cut_925.wav"),
  ]);

  // 2. Listen to "carrom apps?" vs "carrom maps?" (1.8s..2.9s) and closing CTA (19.0s..22.0s)
  await runCommand(FFMPEG_BIN, [
    "-y",
    "-i",
    RAW_WAV,
    "-ss",
    "1.80",
    "-to",
    "2.95",
    path.join(QA_SUB, "hook_apps_check.wav"),
  ]);
  await runCommand(FFMPEG_BIN, [
    "-y",
    "-i",
    RAW_WAV,
    "-ss",
    "19.20",
    "-to",
    "21.95",
    path.join(QA_SUB, "cta_check.wav"),
  ]);

  // 3. Extract 4x2 contact frames for boundary mouth/smile checks around 4.1-4.5s, 7.1-7.4s, and 19.3-21.7s
  await runCommand(FFMPEG_BIN, [
    "-y",
    "-i",
    RAW_VIDEO,
    "-vf",
    "select='between(t,4.08,4.28)+between(t,7.15,7.45)+between(t,19.35,19.65)+between(t,21.35,21.65)',setpts=N/FRAME_RATE/TB,scale=270:480,tile=4x3",
    "-frames:v",
    "1",
    path.join(QA_SUB, "hook_cta_frames.jpg"),
  ]);

  console.log("Probe assets ready in", QA_SUB);
}

/**
 * Clean studio speech EQ (highpass 80Hz, decongest -2dB@300Hz, vocal presence +2.5dB@2800Hz,
 * subtle de-ess -1.5dB@6500Hz, soft compression) applied cleanly BEFORE mastering.
 */
const SPEECH_EQ =
  "highpass=f=80,equalizer=f=300:width_type=o:width=1.4:g=-2.0,equalizer=f=2800:width_type=o:width=1.6:g=2.5,equalizer=f=6500:width_type=o:width=1.2:g=-1.5,acompressor=threshold=-20dB:ratio=2.8:attack=8:release=110:makeup=2";

async function runExport(): Promise<void> {
  const clips9x16 = path.join(PUBLIC_DIR, "clips9x16");
  fs.mkdirSync(clips9x16, { recursive: true });
  fs.mkdirSync(AUDIO_DIR, { recursive: true });

  // Choose winner cut from probe results (9.255 verified clean on "wins." onset)
  const cutArg = process.argv.find((a) => a.startsWith("--cut="))?.split("=")[1] || "9.255";

  // 1. Frame-locked Hook Talking Clip (0.18s .. 7.38s = 7.20s)
  const hookMp4 = path.join(clips9x16, "ugc_hook_talk.mp4");
  const hookWav = path.join(AUDIO_DIR, "ugc_hook_voice.wav");
  await runCommand(FFMPEG_BIN, [
    "-y",
    "-ss",
    "0.18",
    "-to",
    "7.38",
    "-i",
    RAW_VIDEO,
    "-vf",
    "fps=60,scale=1080:1920:flags=lanczos",
    "-af",
    `${SPEECH_EQ},afade=t=in:st=0:d=0.025,afade=t=out:st=7.14:d=0.06`,
    "-c:v",
    "libx264",
    "-preset",
    "medium",
    "-crf",
    "17",
    "-pix_fmt",
    "yuv420p",
    "-c:a",
    "aac",
    "-ar",
    "48000",
    "-b:a",
    "192k",
    hookMp4,
  ]);
  await runCommand(FFMPEG_BIN, ["-y", "-i", hookMp4, "-vn", "-ar", "48000", "-ac", "2", hookWav]);

  // 2. Surgically Cleaned Mid-Body Voiceover (gameplay B-roll covers full canvas here)
  const midWav = path.join(AUDIO_DIR, "ugc_mid_voice.wav");
  const rawMidTmp = path.join(QA_SUB, "_mid_raw_concat.wav");
  const filterConcat = [
    `[0:a]atrim=7.99:9.025,asetpts=PTS-STARTPTS[s1]`,
    `[0:a]atrim=${cutArg}:9.675,asetpts=PTS-STARTPTS[s2]`,
    `[s1][s2]acrossfade=d=0.020:c1=tri:c2=tri[p1]`,
    `[0:a]atrim=10.01:13.72,asetpts=PTS-STARTPTS[s3]`,
    `[p1][s3]acrossfade=d=0.04:c1=tri:c2=tri[p2]`,
    `[0:a]atrim=15.25:16.40,asetpts=PTS-STARTPTS[s4]`,
    `[p2][s4]acrossfade=d=0.04:c1=tri:c2=tri[p3]`,
    `[0:a]atrim=16.66:19.19,asetpts=PTS-STARTPTS[s5]`,
    `[p3][s5]acrossfade=d=0.03:c1=tri:c2=tri[out]`,
  ].join(";");
  await runCommand(FFMPEG_BIN, [
    "-y",
    "-i",
    RAW_WAV,
    "-filter_complex",
    filterConcat,
    "-map",
    "[out]",
    rawMidTmp,
  ]);
  const { stdout: midDurStr } = await runCommand(FFPROBE_BIN, [
    "-v",
    "error",
    "-show_entries",
    "format=duration",
    "-of",
    "default=noprint_wrappers=1:nokey=1",
    rawMidTmp,
  ]);
  const midDur = parseFloat(midDurStr.trim());
  await runCommand(FFMPEG_BIN, [
    "-y",
    "-i",
    rawMidTmp,
    "-af",
    `${SPEECH_EQ},afade=t=in:st=0:d=0.025,afade=t=out:st=${Math.max(0.1, midDur - 0.04).toFixed(3)}:d=0.04`,
    "-ar",
    "48000",
    "-ac",
    "2",
    midWav,
  ]);

  // 3. Frame-locked Returning Creator Closing CTA ("Download Carrom Clash free today." + warm closing smile)
  // Source span: 19.40s .. 21.82s (2.42s duration)
  const ctaMp4 = path.join(clips9x16, "ugc_cta_talk.mp4");
  const ctaWav = path.join(AUDIO_DIR, "ugc_cta_voice.wav");
  await runCommand(FFMPEG_BIN, [
    "-y",
    "-ss",
    "19.40",
    "-to",
    "21.82",
    "-i",
    RAW_VIDEO,
    "-vf",
    "fps=60,scale=1080:1920:flags=lanczos",
    "-af",
    `${SPEECH_EQ},afade=t=in:st=0:d=0.025,afade=t=out:st=2.34:d=0.08`,
    "-c:v",
    "libx264",
    "-preset",
    "medium",
    "-crf",
    "17",
    "-pix_fmt",
    "yuv420p",
    "-c:a",
    "aac",
    "-ar",
    "48000",
    "-b:a",
    "192k",
    ctaMp4,
  ]);
  await runCommand(FFMPEG_BIN, ["-y", "-i", ctaMp4, "-vn", "-ar", "48000", "-ac", "2", ctaWav]);

  // Compute exact 25ms phrase windows on exported midWav for frame-locked B-roll & caption cues
  await runCommand(FFMPEG_BIN, [
    "-i",
    midWav,
    "-af",
    "silencedetect=noise=-28dB:d=0.06",
    "-f",
    "null",
    "-",
  ]).then(({ stderr }) => {
    console.log("--- MID_VOICE SILENCES ---");
    for (const l of stderr.split(/\r?\n/)) {
      if (l.includes("silence_")) console.log(l.replace(/\[silencedetect.*?\]\s*/, "").trim());
    }
  });

  // Print durations & silence verification on all 3 surgical speech stems
  for (const [label, file] of [
    ["hook", hookWav],
    ["mid", midWav],
    ["cta", ctaWav],
  ]) {
    const { stdout: d } = await runCommand(FFPROBE_BIN, [
      "-v",
      "error",
      "-show_entries",
      "format=duration",
      "-of",
      "default=noprint_wrappers=1:nokey=1",
      file,
    ]);
    console.log(`EXPORTED [${label}] ${file} -> ${parseFloat(d.trim()).toFixed(3)}s`);
  }
}

async function main(): Promise<void> {
  const stage = process.argv.find((a) => a.startsWith("--stage="))?.split("=")[1] || "probe";
  if (stage === "probe") {
    await runProbe();
  } else if (stage === "export") {
    await runExport();
  } else {
    throw new Error(`Unknown stage: ${stage}`);
  }
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
