export type SoundEffectName =
  | "fill"
  | "cross"
  | "erase"
  | "mistake"
  | "line_complete"
  | "hint"
  | "undo"
  | "victory"
  | "tap";

let audioCtx: AudioContext | null = null;
let noiseBuf: AudioBuffer | null = null;

function getAudioContext(): AudioContext | null {
  if (typeof window === "undefined") return null;
  const Ctor =
    window.AudioContext ||
    (window as unknown as { webkitAudioContext?: typeof AudioContext }).webkitAudioContext;
  if (!Ctor) return null;
  if (!audioCtx) {
    audioCtx = new Ctor();
  }
  if (audioCtx.state === "suspended") {
    void audioCtx.resume().catch(() => {});
  }
  return audioCtx;
}

function getNoiseBuffer(ctx: AudioContext): AudioBuffer {
  if (noiseBuf && noiseBuf.sampleRate === ctx.sampleRate) return noiseBuf;
  const len = Math.floor(ctx.sampleRate * 0.25);
  const buf = ctx.createBuffer(1, len, ctx.sampleRate);
  const data = buf.getChannelData(0);
  for (let i = 0; i < len; i++) {
    data[i] = Math.random() * 2 - 1;
  }
  noiseBuf = buf;
  return buf;
}

function playWoodHit(
  ctx: AudioContext,
  when: number,
  fStart: number,
  fEnd: number,
  dur: number,
  gainPeak: number,
  noisePeak = 0.08
) {
  const osc = ctx.createOscillator();
  const harmonic = ctx.createOscillator();
  const gain = ctx.createGain();
  const harmGain = ctx.createGain();

  osc.type = "triangle";
  osc.frequency.setValueAtTime(fStart, when);
  osc.frequency.exponentialRampToValueAtTime(Math.max(40, fEnd), when + dur);

  harmonic.type = "sine";
  harmonic.frequency.setValueAtTime(fStart * 2.42, when);
  harmonic.frequency.exponentialRampToValueAtTime(Math.max(80, fEnd * 2.1), when + dur * 0.5);

  gain.gain.setValueAtTime(0.0001, when);
  gain.gain.linearRampToValueAtTime(gainPeak, when + 0.003);
  gain.gain.exponentialRampToValueAtTime(0.0001, when + dur);

  harmGain.gain.setValueAtTime(0.0001, when);
  harmGain.gain.linearRampToValueAtTime(gainPeak * 0.28, when + 0.002);
  harmGain.gain.exponentialRampToValueAtTime(0.0001, when + dur * 0.45);

  osc.connect(gain);
  harmonic.connect(harmGain);
  gain.connect(ctx.destination);
  harmGain.connect(ctx.destination);

  osc.start(when);
  harmonic.start(when);
  osc.stop(when + dur + 0.01);
  harmonic.stop(when + dur + 0.01);

  if (noisePeak > 0) {
    const noise = ctx.createBufferSource();
    noise.buffer = getNoiseBuffer(ctx);
    const filter = ctx.createBiquadFilter();
    filter.type = "bandpass";
    filter.frequency.setValueAtTime(fStart * 2.2, when);
    filter.Q.setValueAtTime(2.2, when);

    const nGain = ctx.createGain();
    nGain.gain.setValueAtTime(noisePeak, when);
    nGain.gain.exponentialRampToValueAtTime(0.0001, when + 0.018);

    noise.connect(filter);
    filter.connect(nGain);
    nGain.connect(ctx.destination);
    noise.start(when);
    noise.stop(when + 0.025);
  }
}

function playKotoPluck(ctx: AudioContext, when: number, freq: number, dur: number, gainPeak: number) {
  const osc1 = ctx.createOscillator();
  const osc2 = ctx.createOscillator();
  const g1 = ctx.createGain();
  const g2 = ctx.createGain();

  osc1.type = "triangle";
  osc1.frequency.setValueAtTime(freq, when);

  osc2.type = "sine";
  osc2.frequency.setValueAtTime(freq * 2, when);

  g1.gain.setValueAtTime(0.0001, when);
  g1.gain.linearRampToValueAtTime(gainPeak, when + 0.005);
  g1.gain.exponentialRampToValueAtTime(0.0001, when + dur);

  g2.gain.setValueAtTime(0.0001, when);
  g2.gain.linearRampToValueAtTime(gainPeak * 0.34, when + 0.003);
  g2.gain.exponentialRampToValueAtTime(0.0001, when + dur * 0.48);

  osc1.connect(g1);
  osc2.connect(g2);
  g1.connect(ctx.destination);
  g2.connect(ctx.destination);

  osc1.start(when);
  osc2.start(when);
  osc1.stop(when + dur + 0.02);
  osc2.stop(when + dur + 0.02);
}

// Japanese Yo-scale pitch multipliers for satisfying swipe-paint melody
const SWIPE_RATIOS = [1.0, 1.06, 1.12, 1.2, 1.26, 1.33];

export function warmUpSoundEngine(): void {
  // Unlocked lazily on first click/tap gesture per browser autoplay policy
}

export function playSfx(name: SoundEffectName, enabled: boolean, streakStep = 0): void {
  if (!enabled) return;
  const ctx = getAudioContext();
  if (!ctx) return;

  const now = ctx.currentTime;
  const ratio = SWIPE_RATIOS[Math.min(Math.max(0, streakStep), SWIPE_RATIOS.length - 1)];

  switch (name) {
    case "fill":
      // Warm Kyoto woodblock stamp "tok"
      playWoodHit(ctx, now, 385 * ratio, 200 * ratio, 0.085, 0.28, 0.08);
      break;
    case "cross":
      // Crisp bamboo pick "tick"
      playWoodHit(ctx, now, 1220 * ratio, 820 * ratio, 0.055, 0.2, 0.07);
      break;
    case "erase": {
      // Soft washi paper brush lift
      const noise = ctx.createBufferSource();
      noise.buffer = getNoiseBuffer(ctx);
      const filter = ctx.createBiquadFilter();
      filter.type = "bandpass";
      filter.frequency.setValueAtTime(900, now);
      filter.frequency.exponentialRampToValueAtTime(320, now + 0.07);
      const g = ctx.createGain();
      g.gain.setValueAtTime(0.001, now);
      g.gain.linearRampToValueAtTime(0.14, now + 0.015);
      g.gain.exponentialRampToValueAtTime(0.0001, now + 0.08);
      noise.connect(filter);
      filter.connect(g);
      g.connect(ctx.destination);
      noise.start(now);
      noise.stop(now + 0.09);
      break;
    }
    case "mistake":
      // Warm damped low taiko double-thud
      playWoodHit(ctx, now, 168, 92, 0.2, 0.34, 0.05);
      playWoodHit(ctx, now + 0.055, 145, 80, 0.18, 0.24, 0.03);
      break;
    case "line_complete":
      // Sparkling two-note pentatonic koto chime (D5 -> A5)
      playKotoPluck(ctx, now, 587.33, 0.34, 0.24);
      playKotoPluck(ctx, now + 0.075, 880.0, 0.38, 0.27);
      break;
    case "hint":
      // Shimmering brass temple chime (A5 -> E6)
      playKotoPluck(ctx, now, 880.0, 0.36, 0.2);
      playKotoPluck(ctx, now + 0.055, 1318.51, 0.42, 0.22);
      break;
    case "undo":
      // Reverse crisp paper-wood double flick
      playWoodHit(ctx, now, 540, 380, 0.05, 0.18, 0.05);
      playWoodHit(ctx, now + 0.045, 380, 250, 0.06, 0.16, 0.04);
      break;
    case "victory":
      // Rich Kyoto Yo-scale pentatonic fanfare (D5 -> E5 -> G5 -> A5 -> D6 chord)
      playKotoPluck(ctx, now, 587.33, 0.58, 0.22);
      playKotoPluck(ctx, now + 0.085, 659.25, 0.58, 0.22);
      playKotoPluck(ctx, now + 0.17, 783.99, 0.64, 0.24);
      playKotoPluck(ctx, now + 0.255, 880.0, 0.72, 0.26);
      playKotoPluck(ctx, now + 0.35, 1174.66, 0.9, 0.3);
      playKotoPluck(ctx, now + 0.35, 587.33, 0.9, 0.16);
      playKotoPluck(ctx, now + 0.35, 880.0, 0.85, 0.14);
      break;
    case "tap":
      // Crisp micro woodblock click
      playWoodHit(ctx, now, 720, 470, 0.036, 0.15, 0.05);
      break;
  }
}
