import * as fs from "node:fs";
import * as path from "node:path";
import {
  AlignedBeat,
  FFMPEG_BIN,
  getGeminiClient,
  getLangPaths,
  getMediaDuration,
  loadBlueprint,
  parseLangArg,
  PromoLang,
  PUBLIC_DIR,
  runCommand,
  TimelineManifest,
  WordTiming,
} from "./common.ts";

const VOICE_OFFSET_SEC = 0.30; // Let opening whoosh + Break Shot impact land before first syllable!
const END_CARD_HOLD_SEC = 1.65;

function parseOffsetToSec(offset: string | number | undefined): number {
  if (typeof offset === "number") return offset;
  if (!offset) return 0;
  const s = String(offset).trim();
  if (s.endsWith("s")) return parseFloat(s.slice(0, -1)) || 0;
  return parseFloat(s) || 0;
}

function normWord(w: string): string {
  return w
    .toLowerCase()
    .replace(/[.,!?;:'"’‘“”()—–\-&•]/g, "")
    .trim();
}

function formatSrtTime(sec: number): string {
  const clamped = Math.max(0, sec);
  const h = Math.floor(clamped / 3600);
  const m = Math.floor((clamped % 3600) / 60);
  const s = Math.floor(clamped % 60);
  const ms = Math.round((clamped - Math.floor(clamped)) * 1000);
  return `${String(h).padStart(2, "0")}:${String(m).padStart(2, "0")}:${String(s).padStart(2, "0")},${String(ms).padStart(3, "0")}`;
}

async function transcribeWithWordOffsets(
  wavPath: string,
  lang: PromoLang
): Promise<{ fullTranscript: string; words: { text: string; startSec: number; endSec: number }[] }> {
  const client = getGeminiClient("v1beta");
  const uploaded = await client.files.upload({
    file: wavPath,
    config: { mimeType: "audio/wav" },
  });

  const response: any = await client.interactions.create({
    model: "gemini-3.5-transcribe",
    input: [
      {
        type: "audio",
        uri: uploaded.uri,
        mime_type: uploaded.mimeType || "audio/wav",
      },
    ] as any,
    generation_config: {
      transcription_config: {
        language_codes: lang === "hi" ? ["hi-IN", "en-IN"] : ["en-IN", "en-US"],
        custom_vocabulary: ["Carrom Clash", "striker", "Queen", "Trick Shots", "1v1", "2v2"],
        mode: {
          type: "verbatim",
          timestamp_granularities: ["word"],
        },
      },
    } as any,
  });

  const words: { text: string; startSec: number; endSec: number }[] = [];
  const textParts: string[] = [];
  for (const step of response?.steps ?? []) {
    for (const content of step?.content ?? []) {
      if (typeof content?.text === "string" && content.text.trim()) {
        textParts.push(content.text.trim());
      }
      for (const ann of content?.annotations ?? []) {
        if (ann?.type === "word_info") {
          words.push({
            text: ann.text ?? "",
            startSec: parseOffsetToSec(ann.start_offset),
            endSec: parseOffsetToSec(ann.end_offset),
          });
        }
      }
    }
  }
  return {
    fullTranscript: textParts.join(" ").trim() || words.map((w) => w.text).join(" "),
    words,
  };
}

async function detectVoiceEndSec(wavPath: string, fallbackDur: number): Promise<number> {
  // Check trailing silence to know exact spoken end
  try {
    const childRes = await runCommand(FFMPEG_BIN, ["-i", wavPath, "-af", "silencedetect=noise=-38dB:d=0.12", "-f", "null", "-"]);
    const out = childRes.stderr;
    const matches = [...out.matchAll(/silence_start:\s*([0-9.]+)/g)];
    if (matches.length > 0) {
      const lastSil = parseFloat(matches[matches.length - 1][1]);
      if (lastSil > fallbackDur * 0.7 && lastSil <= fallbackDur) {
        return lastSil;
      }
    }
  } catch {
    // non-fatal
  }
  return fallbackDur;
}

function alignWordsToTimeline(
  ttsTokens: { beatIdx: number; word: string; norm: string }[],
  captionBeats: string[][],
  asrWords: { text: string; startSec: number; endSec: number }[],
  voiceDurSec: number,
  totalVideoDurSec: number
): WordTiming[][] {
  // Expand display tokens grouped by beat alongside phonetic expansion weights
  const flatCap: { beatIdx: number; word: string; norm: string; weight: number }[] = [];
  captionBeats.forEach((tokens, beatIdx) => {
    for (const w of tokens) {
      const n = normWord(w);
      // Numbers like 1v1, 2v2, 20 carry multiple spoken syllables
      const extraWeight = /\d/.test(w) ? Math.max(6, n.length * 2) : Math.max(2, n.length);
      flatCap.push({ beatIdx, word: w, norm: n, weight: extraWeight });
    }
  });

  const cleanAsr = asrWords
    .map((w) => ({
      text: w.text,
      norm: normWord(w.text),
      startSec: w.startSec + VOICE_OFFSET_SEC,
      endSec: Math.max(w.startSec + 0.05, w.endSec) + VOICE_OFFSET_SEC,
    }))
    .filter((w) => w.norm.length > 0);

  const N = flatCap.length;
  const M = cleanAsr.length;
  const speechStart = cleanAsr.length ? cleanAsr[0].startSec : VOICE_OFFSET_SEC;
  const speechEnd = cleanAsr.length
    ? cleanAsr[cleanAsr.length - 1].endSec
    : VOICE_OFFSET_SEC + voiceDurSec;

  const anchors: { cIdx: number; aIdx: number }[] = [];
  if (M >= Math.max(10, Math.floor(N * 0.4))) {
    const dp: number[][] = Array.from({ length: N + 1 }, () => new Array(M + 1).fill(0));
    const isMatch = (a: string, b: string): boolean => {
      if (!a || !b) return false;
      if (a === b) return true;
      if (a === "1v1" && (b === "one" || b === "v" || b === "1v1")) return true;
      if (a === "2v2" && (b === "two" || b === "v" || b === "2v2")) return true;
      if (a === "20" && (b === "twenty" || b === "bees" || b === "बीस")) return true;
      if (a === "vs" && b === "versus") return true;
      if (a === "स्वागत" && b.startsWith("swagat")) return true;
      if (a === "स्लाइड" && (b.startsWith("slide") || b === "स्लाइड")) return true;
      if (a === "निशाना" && b.startsWith("nishan")) return true;
      if (a === "पॉकेट" && b.startsWith("pocket")) return true;
      if (a === "कवर" && b.startsWith("cover")) return true;
      if (a === "ऑनलाइन" && b.startsWith("online")) return true;
      if (a === "ऑफलाइन" && b.startsWith("offline")) return true;
      if (a === "स्पिन" && b.startsWith("spin")) return true;
      if (a === "लाइव" && b.startsWith("live")) return true;
      if (a === "चैट" && b.startsWith("chat")) return true;
      if (a === "फ्री" && b.startsWith("free")) return true;
      if (a === "डाउनलोड" && b.startsWith("download")) return true;
      if (a.length >= 4 && b.length >= 4 && (a.startsWith(b.slice(0, 4)) || b.startsWith(a.slice(0, 4)))) return true;
      return false;
    };

    for (let i = 1; i <= N; i++) {
      for (let j = 1; j <= M; j++) {
        const posDiff = Math.abs(i / N - j / M);
        if (posDiff < 0.25 && isMatch(flatCap[i - 1].norm, cleanAsr[j - 1].norm)) {
          dp[i][j] = dp[i - 1][j - 1] + 1;
        } else {
          dp[i][j] = Math.max(dp[i - 1][j], dp[i][j - 1]);
        }
      }
    }

    let i = N;
    let j = M;
    while (i > 0 && j > 0) {
      const posDiff = Math.abs(i / N - j / M);
      if (
        posDiff < 0.25 &&
        isMatch(flatCap[i - 1].norm, cleanAsr[j - 1].norm) &&
        dp[i][j] === dp[i - 1][j - 1] + 1
      ) {
        anchors.push({ cIdx: i - 1, aIdx: j - 1 });
        i--;
        j--;
      } else if (dp[i - 1][j] >= dp[i][j - 1]) {
        i--;
      } else {
        j--;
      }
    }
    anchors.reverse();
  }

  console.log(
    `  Aligned ${anchors.length}/${N} exact display-word anchors (ASR words=${M}, window=${speechStart.toFixed(2)}s..${speechEnd.toFixed(2)}s, total=${totalVideoDurSec.toFixed(2)}s)`
  );

  const timed: WordTiming[] = new Array(N);
  const fillRange = (cStart: number, cEnd: number, secStart: number, secEnd: number) => {
    if (cEnd <= cStart) return;
    const span = Math.max(0.06 * (cEnd - cStart), secEnd - secStart);
    let totalW = 0;
    for (let k = cStart; k < cEnd; k++) totalW += flatCap[k].weight;
    let cur = secStart;
    for (let k = cStart; k < cEnd; k++) {
      const dur = (flatCap[k].weight / totalW) * span;
      const st = Number(cur.toFixed(3));
      const en = Number((k === cEnd - 1 ? Math.max(st + 0.05, secStart + span) : cur + dur).toFixed(3));
      timed[k] = { word: flatCap[k].word, startSec: st, endSec: en };
      cur += dur;
    }
  };

  let prevC = 0;
  let prevSec = speechStart;
  for (const anc of anchors) {
    const aWord = cleanAsr[anc.aIdx];
    const ancStart = Math.max(prevSec, aWord.startSec);
    const ancEnd = Math.max(ancStart + 0.06, aWord.endSec);
    if (anc.cIdx > prevC) {
      fillRange(prevC, anc.cIdx, prevSec, ancStart);
    }
    timed[anc.cIdx] = {
      word: flatCap[anc.cIdx].word,
      startSec: Number(ancStart.toFixed(3)),
      endSec: Number(ancEnd.toFixed(3)),
    };
    prevC = anc.cIdx + 1;
    prevSec = ancEnd;
  }
  if (prevC < N) {
    fillRange(prevC, N, prevSec, Math.max(prevSec + 0.25, speechEnd));
  }

  const perBeat: WordTiming[][] = captionBeats.map(() => []);
  flatCap.forEach((ft, idx) => {
    perBeat[ft.beatIdx].push(timed[idx]);
  });
  return perBeat;
}

async function main(): Promise<void> {
  const lang = parseLangArg();
  const paths = getLangPaths(lang);
  const bp = loadBlueprint(lang);
  const wavPath = path.join(PUBLIC_DIR, paths.voRel);
  if (!fs.existsSync(wavPath)) {
    throw new Error(`Missing voiceover: ${wavPath}`);
  }

  const wavDur = await getMediaDuration(wavPath);
  console.log(`Transcribing [${lang}] ${wavPath} (wavDur=${wavDur.toFixed(2)}s)...`);
  const asr = await transcribeWithWordOffsets(wavPath, lang);
  console.log(`  ASR Full Transcript: "${asr.fullTranscript}"`);
  fs.mkdirSync(paths.qaDir, { recursive: true });
  fs.writeFileSync(paths.asrPath, JSON.stringify(asr, null, 2));

  const asrEndSec = asr.words.length > 0 ? Math.max(...asr.words.map((w) => w.endSec)) : wavDur;
  const effectiveSpeechEnd = Math.max(wavDur * 0.92, Math.min(wavDur, Math.max(wavDur, asrEndSec)));
  const rawTotal = VOICE_OFFSET_SEC + effectiveSpeechEnd + END_CARD_HOLD_SEC;
  const totalDurationSec = Number(Math.max(20.5, Math.min(24.9, rawTotal)).toFixed(3));

  const ttsTokens: { beatIdx: number; word: string; norm: string }[] = [];
  const captionBeats = bp.beats.map((b, idx) => {
    for (const tw of b.ttsText.split(/\s+/).filter(Boolean)) {
      ttsTokens.push({ beatIdx: idx, word: tw, norm: normWord(tw) });
    }
    return b.captionText
      .split(/\s+/)
      .filter((t) => t !== "•" && Boolean(t));
  });

  const beatWords = alignWordsToTimeline(ttsTokens, captionBeats, asr.words, effectiveSpeechEnd, totalDurationSec);

  const alignedBeats: AlignedBeat[] = bp.beats.map((b, idx) => {
    const words = beatWords[idx];
    const startSec = idx === 0 ? 0 : Number(Math.max(0, words[0].startSec - 0.14).toFixed(3));
    const endSec =
      idx === bp.beats.length - 1
        ? totalDurationSec
        : Number(Math.max(startSec + 0.5, beatWords[idx + 1][0].startSec - 0.14).toFixed(3));
    return {
      ...b,
      startSec,
      endSec,
      durationSec: Number((endSec - startSec).toFixed(3)),
      words,
    };
  });

  const manifest: TimelineManifest = {
    lang,
    brandName: bp.campaign.brandName,
    shortName: bp.campaign.shortName,
    width: bp.campaign.width,
    height: bp.campaign.height,
    fps: bp.campaign.fps,
    totalDurationSec,
    voiceoverFile: paths.voRel,
    musicAndSfxFile: paths.bedRel,
    accentColor: bp.campaign.accentColor,
    secondaryAccentColor: bp.campaign.secondaryAccentColor,
    emeraldCtaColor: bp.campaign.emeraldCtaColor,
    stageBgColor: bp.campaign.stageBgColor,
    tagline: bp.campaign.tagline,
    ctaTitle: bp.campaign.ctaTitle,
    ctaSubtitle: bp.campaign.ctaSubtitle,
    ctaChips: bp.campaign.ctaChips,
    ctaButtonText: bp.campaign.ctaButtonText,
    ctaStoreBadges: bp.campaign.ctaStoreBadges,
    beats: alignedBeats,
  };

  fs.mkdirSync(path.dirname(paths.finalSrt), { recursive: true });
  fs.writeFileSync(paths.timelinePath, JSON.stringify(manifest, null, 2));

  // Build pause-aware, overlap-free .srt sidecar matching CapCutCaptions phrase grouping
  const rawCues: { start: number; end: number; text: string }[] = [];
  for (const beat of alignedBeats) {
    let chunk: WordTiming[] = [];
    for (let wi = 0; wi < beat.words.length; wi++) {
      const w = beat.words[wi];
      const prev = chunk[chunk.length - 1];
      const nextTok = beat.words[wi + 1];
      const gap = prev ? w.startSec - prev.endSec : 0;
      const clause = prev ? /[.,!?:;]$/.test(prev.word) : false;
      const chars = chunk.map((x) => x.word).join(" ").length;
      const nextChars = (chunk.length > 0 ? chars + 1 : 0) + w.word.length;
      const keepTogether =
        prev &&
        ((/^carrom$/i.test(prev.word) && /^clash/i.test(w.word)) ||
          (/^vs$/i.test(prev.word) && /^computer/i.test(w.word))) &&
        nextChars <= 28;
      const wouldSplitPair =
        nextTok &&
        ((/^carrom$/i.test(w.word) && /^clash/i.test(nextTok.word)) ||
          (/^vs$/i.test(w.word) && /^computer/i.test(nextTok.word))) &&
        chunk.length >= 2;

      if (
        chunk.length > 0 &&
        !keepTogether &&
        (wouldSplitPair || gap >= 0.25 || clause || chunk.length >= 3 || nextChars > 25)
      ) {
        rawCues.push({
          start: chunk[0].startSec,
          end: chunk[chunk.length - 1].endSec + 0.06,
          text: chunk.map((x) => x.word).join(" "),
        });
        chunk = [];
      }
      chunk.push(w);
    }
    if (chunk.length > 0) {
      rawCues.push({
        start: chunk[0].startSec,
        end: chunk[chunk.length - 1].endSec + 0.08,
        text: chunk.map((x) => x.word).join(" "),
      });
    }
  }
  const srtLines: string[] = rawCues.map((cue, idx) => {
    const nextStart = rawCues[idx + 1]?.start ?? Infinity;
    const clampedEnd = Math.max(cue.start + 0.05, Math.min(cue.end, nextStart - 0.02));
    return `${idx + 1}\n${formatSrtTime(cue.start)} --> ${formatSrtTime(clampedEnd)}\n${cue.text}\n`;
  });
  fs.writeFileSync(paths.finalSrt, srtLines.join("\n"));

  for (const b of alignedBeats) {
    console.log(`  [${b.id}] ${b.startSec.toFixed(2)}s -> ${b.endSec.toFixed(2)}s (${b.durationSec.toFixed(2)}s)`);
  }
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
