import { createAudioPlayer, setAudioModeAsync, type AudioPlayer } from "expo-audio";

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

const SFX_ASSETS: Record<SoundEffectName, number> = {
  fill: require("../../assets/sfx/fill.wav"),
  cross: require("../../assets/sfx/cross.wav"),
  erase: require("../../assets/sfx/erase.wav"),
  mistake: require("../../assets/sfx/mistake.wav"),
  line_complete: require("../../assets/sfx/line_complete.wav"),
  hint: require("../../assets/sfx/hint.wav"),
  undo: require("../../assets/sfx/undo.wav"),
  victory: require("../../assets/sfx/victory.wav"),
  tap: require("../../assets/sfx/tap.wav")
};

// Polyphonic voice pools so fast swipe-painting never cuts off the previous woodblock "tok"
const POOL_SIZE: Partial<Record<SoundEffectName, number>> = {
  fill: 3,
  cross: 3,
  tap: 2
};

const pools: Partial<Record<SoundEffectName, AudioPlayer[]>> = {};
const cursors: Partial<Record<SoundEffectName, number>> = {};
let audioModeReady = false;

async function ensureAudioMode() {
  if (audioModeReady) return;
  audioModeReady = true;
  try {
    await setAudioModeAsync({
      playsInSilentMode: false,
      interruptionMode: "mixWithOthers",
      interruptionModeAndroid: "duckOthers",
      allowsRecording: false,
      shouldPlayInBackground: false
    });
  } catch {
    // Non-fatal on simulators or restricted audio focus states
  }
}

function getPool(name: SoundEffectName): AudioPlayer[] {
  let pool = pools[name];
  if (!pool) {
    const count = POOL_SIZE[name] ?? 1;
    pool = Array.from({ length: count }, () => createAudioPlayer(SFX_ASSETS[name]));
    pools[name] = pool;
    cursors[name] = 0;
  }
  return pool;
}

export function warmUpSoundEngine(): void {
  void ensureAudioMode();
  (["fill", "cross", "tap", "line_complete", "mistake"] as SoundEffectName[]).forEach((k) => {
    try {
      getPool(k);
    } catch {
      // Ignore preload errors
    }
  });
}

// Gentle Yo-scale playback rate climb while dragging across cells
const SWIPE_RATES = [0.96, 1.0, 1.05, 1.11, 1.17, 1.22];

export function playSfx(name: SoundEffectName, enabled: boolean, streakStep = 0): void {
  if (!enabled) return;
  void ensureAudioMode();
  try {
    const pool = getPool(name);
    const idx = (cursors[name] ?? 0) % pool.length;
    cursors[name] = idx + 1;
    const player = pool[idx];

    if (name === "fill" || name === "cross") {
      const rate = SWIPE_RATES[Math.min(streakStep, SWIPE_RATES.length - 1)];
      try {
        player.setPlaybackRate(rate, "low");
      } catch {
        // Optional pitch shift
      }
    }

    void player
      .seekTo(0)
      .then(() => {
        player.play();
      })
      .catch(() => {
        try {
          player.play();
        } catch {
          // Ignore playback race
        }
      });
  } catch {
    // Non-fatal audio safeguard
  }
}
