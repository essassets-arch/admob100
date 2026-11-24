export type StudioSfxName =
  | "countdown_tick"
  | "countdown_go"
  | "cue_marker"
  | "transport_click"
  | "mirror_flip"
  | "take_saved"
  | "speed_tick"
  | "tap"
  | "error";

let audioCtx: AudioContext | null = null;
let noiseBuf: AudioBuffer | null = null;

function getCtx(): AudioContext | null {
  if (typeof window === "undefined") return null;
  const Ctor =
    window.AudioContext ||
    (window as unknown as { webkitAudioContext?: typeof AudioContext }).webkitAudioContext;
  if (!Ctor) return null;
  if (!audioCtx) audioCtx = new Ctor();
  if (audioCtx.state === "suspended") void audioCtx.resume().catch(() => {});
  return audioCtx;
}

function getNoise(ctx: AudioContext): AudioBuffer {
  if (noiseBuf && noiseBuf.sampleRate === ctx.sampleRate) return noiseBuf;
  const len = Math.floor(ctx.sampleRate * 0.25);
  const buf = ctx.createBuffer(1, len, ctx.sampleRate);
  const data = buf.getChannelData(0);
  for (let i = 0; i < len; i++) data[i] = Math.random() * 2 - 1;
  noiseBuf = buf;
  return buf;
}

function tone(ctx: AudioContext, when: number, freq: number, dur: number, peak: number, type: OscillatorType = "sine") {
  const osc = ctx.createOscillator();
  const gain = ctx.createGain();
  osc.type = type;
  osc.frequency.setValueAtTime(freq, when);
  gain.gain.setValueAtTime(0.0001, when);
  gain.gain.linearRampToValueAtTime(peak, when + 0.004);
  gain.gain.exponentialRampToValueAtTime(0.0001, when + dur);
  osc.connect(gain);
  gain.connect(ctx.destination);
  osc.start(when);
  osc.stop(when + dur + 0.015);
}

function mechClick(ctx: AudioContext, when: number, fHigh: number, fLow: number, dur: number, peak: number) {
  const osc = ctx.createOscillator();
  const gain = ctx.createGain();
  osc.type = "triangle";
  osc.frequency.setValueAtTime(fHigh, when);
  osc.frequency.exponentialRampToValueAtTime(Math.max(40, fLow), when + dur);
  gain.gain.setValueAtTime(0.0001, when);
  gain.gain.linearRampToValueAtTime(peak, when + 0.002);
  gain.gain.exponentialRampToValueAtTime(0.0001, when + dur);
  osc.connect(gain);
  gain.connect(ctx.destination);
  osc.start(when);
  osc.stop(when + dur + 0.01);

  const noise = ctx.createBufferSource();
  noise.buffer = getNoise(ctx);
  const filter = ctx.createBiquadFilter();
  filter.type = "bandpass";
  filter.frequency.setValueAtTime(fHigh * 1.4, when);
  const ng = ctx.createGain();
  ng.gain.setValueAtTime(peak * 0.35, when);
  ng.gain.exponentialRampToValueAtTime(0.0001, when + 0.014);
  noise.connect(filter);
  filter.connect(ng);
  ng.connect(ctx.destination);
  noise.start(when);
  noise.stop(when + 0.02);
}

export function warmUpStudioSfx(): void {
  // Unlocked lazily on first user interaction per browser policy
}

export function playStudioSfx(name: StudioSfxName, enabled: boolean): void {
  if (!enabled) return;
  const ctx = getCtx();
  if (!ctx) return;
  const now = ctx.currentTime;

  switch (name) {
    case "countdown_tick":
      // Authentic SMPTE 1000 Hz 2-pop countdown pip
      tone(ctx, now, 1000, 0.095, 0.24, "sine");
      break;
    case "countdown_go":
      // Broadcast rolling chime (1000 -> 1500 Hz)
      tone(ctx, now, 1000, 0.08, 0.18, "sine");
      tone(ctx, now + 0.055, 1500, 0.18, 0.28, "triangle");
      break;
    case "cue_marker":
      // Director cue glass chime
      tone(ctx, now, 1174.66, 0.24, 0.18, "triangle");
      tone(ctx, now + 0.04, 1760, 0.22, 0.14, "sine");
      break;
    case "transport_click":
      // Heavy Blackmagic/RED hardware detent click
      mechClick(ctx, now, 820, 260, 0.055, 0.3);
      break;
    case "mirror_flip":
      // Mechanical beam-splitter prism shutter flip
      mechClick(ctx, now, 1450, 620, 0.04, 0.24);
      mechClick(ctx, now + 0.048, 680, 240, 0.07, 0.28);
      break;
    case "take_saved": {
      // Crisp cinema clapboard slate snap ("CLACK!")
      const noise = ctx.createBufferSource();
      noise.buffer = getNoise(ctx);
      const hp = ctx.createBiquadFilter();
      hp.type = "highpass";
      hp.frequency.setValueAtTime(900, now);
      const ng = ctx.createGain();
      ng.gain.setValueAtTime(0.36, now);
      ng.gain.exponentialRampToValueAtTime(0.0001, now + 0.045);
      noise.connect(hp);
      hp.connect(ng);
      ng.connect(ctx.destination);
      noise.start(now);
      noise.stop(now + 0.06);
      mechClick(ctx, now, 1180, 480, 0.065, 0.25);
      tone(ctx, now + 0.055, 880, 0.14, 0.12, "triangle");
      break;
    }
    case "speed_tick":
      // Precision rotary jog-wheel encoder detent tick
      mechClick(ctx, now, 1650, 1050, 0.025, 0.18);
      break;
    case "tap":
      mechClick(ctx, now, 960, 520, 0.032, 0.16);
      break;
    case "error":
      tone(ctx, now, 220, 0.085, 0.22, "sawtooth");
      tone(ctx, now + 0.095, 185, 0.095, 0.22, "sawtooth");
      break;
  }
}
