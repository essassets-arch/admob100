/**
 * @emperor/core-audio
 *
 * Shared zero-latency Web Audio API synthesizer + audio pack metadata
 * used across Emperor Smart Solutions Expo apps for instant tactile feedback.
 */

export type BrandCueName =
  | "tap"
  | "reward_claim"
  | "level_up"
  | "coin_chime"
  | "unlock"
  | "queue_shift"
  | "error_thud";

interface ToneStep {
  freqHz: number;
  durationSec: number;
  delaySec?: number;
  type?: OscillatorType;
  gain?: number;
}

const CUE_RECIPES: Record<BrandCueName, ToneStep[]> = {
  tap: [{ freqHz: 520, durationSec: 0.045, type: "triangle", gain: 0.08 }],
  coin_chime: [
    { freqHz: 880, durationSec: 0.07, type: "sine", gain: 0.1 },
    { freqHz: 1318.5, durationSec: 0.14, delaySec: 0.055, type: "sine", gain: 0.11 }
  ],
  reward_claim: [
    { freqHz: 523.25, durationSec: 0.09, type: "triangle", gain: 0.11 },
    { freqHz: 659.25, durationSec: 0.09, delaySec: 0.07, type: "triangle", gain: 0.11 },
    { freqHz: 783.99, durationSec: 0.11, delaySec: 0.14, type: "triangle", gain: 0.12 },
    { freqHz: 1046.5, durationSec: 0.24, delaySec: 0.22, type: "sine", gain: 0.13 }
  ],
  level_up: [
    { freqHz: 440, durationSec: 0.09, type: "sine", gain: 0.1 },
    { freqHz: 554.37, durationSec: 0.09, delaySec: 0.08, type: "sine", gain: 0.1 },
    { freqHz: 659.25, durationSec: 0.11, delaySec: 0.16, type: "sine", gain: 0.11 },
    { freqHz: 880, durationSec: 0.26, delaySec: 0.25, type: "triangle", gain: 0.13 }
  ],
  unlock: [
    { freqHz: 587.33, durationSec: 0.08, type: "triangle", gain: 0.1 },
    { freqHz: 880, durationSec: 0.18, delaySec: 0.07, type: "sine", gain: 0.12 }
  ],
  queue_shift: [{ freqHz: 640, durationSec: 0.055, type: "sine", gain: 0.07 }],
  error_thud: [{ freqHz: 165, durationSec: 0.11, type: "sawtooth", gain: 0.08 }]
};

let sharedCtx: AudioContext | null = null;

function getWebAudioContext(): AudioContext | null {
  const g = globalThis as unknown as {
    AudioContext?: new () => AudioContext;
    webkitAudioContext?: new () => AudioContext;
  };
  const Ctor = g.AudioContext ?? g.webkitAudioContext;
  if (!Ctor) return null;
  if (!sharedCtx) sharedCtx = new Ctor();
  if (sharedCtx.state === "suspended") {
    sharedCtx.resume().catch(() => {});
  }
  return sharedCtx;
}

/**
 * Plays a crisp synthesized brand cue on Web (silently no-ops on non-Web runtimes
 * where native apps play bundled `.wav` pools via `expo-audio`).
 */
export function playWebBrandCue(cue: BrandCueName, enabled = true): void {
  if (!enabled) return;
  try {
    const ctx = getWebAudioContext();
    if (!ctx) return;
    const steps = CUE_RECIPES[cue];
    const now = ctx.currentTime;
    for (const step of steps) {
      const osc = ctx.createOscillator();
      const gain = ctx.createGain();
      const start = now + (step.delaySec ?? 0);
      const peak = step.gain ?? 0.1;
      osc.type = step.type ?? "sine";
      osc.frequency.setValueAtTime(step.freqHz, start);
      gain.gain.setValueAtTime(0.0001, start);
      gain.gain.exponentialRampToValueAtTime(peak, start + 0.012);
      gain.gain.exponentialRampToValueAtTime(0.0001, start + step.durationSec);
      osc.connect(gain);
      gain.connect(ctx.destination);
      osc.start(start);
      osc.stop(start + step.durationSec + 0.02);
    }
  } catch {
    // Graceful no-op if audio is locked
  }
}
