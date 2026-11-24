import { createAudioPlayer, setAudioModeAsync, type AudioPlayer } from "expo-audio";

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

const SFX_ASSETS: Record<StudioSfxName, number> = {
  countdown_tick: require("../../assets/sfx/countdown_tick.wav"),
  countdown_go: require("../../assets/sfx/countdown_go.wav"),
  cue_marker: require("../../assets/sfx/cue_marker.wav"),
  transport_click: require("../../assets/sfx/transport_click.wav"),
  mirror_flip: require("../../assets/sfx/mirror_flip.wav"),
  take_saved: require("../../assets/sfx/take_saved.wav"),
  speed_tick: require("../../assets/sfx/speed_tick.wav"),
  tap: require("../../assets/sfx/tap.wav"),
  error: require("../../assets/sfx/error.wav")
};

const POOL_SIZE: Partial<Record<StudioSfxName, number>> = {
  speed_tick: 3,
  transport_click: 2,
  tap: 2
};

const pools: Partial<Record<StudioSfxName, AudioPlayer[]>> = {};
const cursors: Partial<Record<StudioSfxName, number>> = {};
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
    // Non-fatal
  }
}

function getPool(name: StudioSfxName): AudioPlayer[] {
  let pool = pools[name];
  if (!pool) {
    const count = POOL_SIZE[name] ?? 1;
    pool = Array.from({ length: count }, () => createAudioPlayer(SFX_ASSETS[name]));
    pools[name] = pool;
    cursors[name] = 0;
  }
  return pool;
}

export function warmUpStudioSfx(): void {
  void ensureAudioMode();
  (["transport_click", "countdown_tick", "countdown_go", "speed_tick", "mirror_flip"] as StudioSfxName[]).forEach(
    (k) => {
      try {
        getPool(k);
      } catch {
        // Ignore preload error
      }
    }
  );
}

export function playStudioSfx(name: StudioSfxName, enabled: boolean): void {
  if (!enabled) return;
  void ensureAudioMode();
  try {
    const pool = getPool(name);
    const idx = (cursors[name] ?? 0) % pool.length;
    cursors[name] = idx + 1;
    const player = pool[idx];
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
    // Non-fatal
  }
}
