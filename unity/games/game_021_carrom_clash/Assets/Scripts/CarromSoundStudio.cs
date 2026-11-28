using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Emperor.CarromClash
{
    /// <summary>
    /// 100% Authentic Carrom Club Tactile Foley Synthesizer (Mobile-Mastered + WebGL Zero-Latency Bridge).
    /// On WebGL Safari/Chrome, routes through our unlocked 'playback' WebAudio synth in CarromWebBridge.jslib
    /// for instant tap-1 audio even in iPhone Silent Mode with zero 22ms Unity DSP wakeup lag.
    /// On Native Android/iOS/Editor, uses mobile-mastered 115-290ms Unity PCM clips + silent DAC keep-alive.
    /// </summary>
    public class CarromSoundStudio : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void CarromUnlockWebAudio();
        [DllImport("__Internal")] private static extern void CarromPlayWebSfx(int cueId, float volume, float pitch);
#endif

        private const int CueTap = 0;
        private const int CuePowderSlide = 1;
        private const int CueAimTick = 2;
        private const int CueStrikerFlick = 3;
        private const int CueClack = 4;
        private const int CueCushion = 5;
        private const int CuePocket = 6;
        private const int CueQueen = 7;
        private const int CueFoul = 8;
        private const int CueKitBox = 9;
        private const int CueVictory = 10;

        private AudioSource _sfxSource;
        private AudioSource _keepAliveSource;
        private AudioClip _woodCoinTapClip;
        private AudioClip _powderSlideClip;
        private AudioClip _aimDrawTickClip;
        private AudioClip _strikerFlickClip;
        private AudioClip _clackClip;
        private AudioClip _cushionClip;
        private AudioClip _pocketClip;
        private AudioClip _queenClip;
        private AudioClip _foulClip;
        private AudioClip _victoryClip;
        private AudioClip _kitBoxClip;

        private float _lastTapTime = -10f;
        private float _lastPowderTime = -10f;
        private float _lastAimTickTime = -10f;
        private float _lastClackTime = -10f;
        private float _lastCushionTime = -10f;

        public bool Muted { get; private set; }

        private void Awake()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // WebGL uses direct zero-latency WebAudio bridge (CarromPlayWebSfx); skip heavy Awake PCM buffer allocation.
            return;
#else
            _sfxSource = gameObject.GetComponent<AudioSource>();
            if (_sfxSource == null) _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _woodCoinTapClip = BuildWoodCoinTapClip();
            _powderSlideClip = BuildPowderSlideClip();
            _aimDrawTickClip = BuildAimDrawTickClip();
            _strikerFlickClip = BuildStrikerFlickClip();
            _clackClip = BuildClackClip();
            _cushionClip = BuildCushionClip();
            _pocketClip = BuildPocketClip();
            _queenClip = BuildSantoorQueenClip();
            _foulClip = BuildFoulClip();
            _kitBoxClip = BuildKitBoxOpenClip();
            _victoryClip = BuildClubVictoryClip();

            // Ultra-quiet (-90 dB) keep-alive stream prevents mobile phone speaker DACs from sleeping between taps
            _keepAliveSource = gameObject.AddComponent<AudioSource>();
            _keepAliveSource.spatialBlend = 0f;
            _keepAliveSource.loop = true;
            _keepAliveSource.volume = 0.00005f;
            var silence = AudioClip.Create("sfx_dac_keepalive", 4410, 1, 44100, false);
            silence.SetData(new float[4410], 0);
            _keepAliveSource.clip = silence;
            _keepAliveSource.Play();
#endif
        }

        public void UnlockAudio()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            CarromUnlockWebAudio();
#endif
        }

        public void SetMuted(bool muted)
        {
            Muted = muted;
            if (_sfxSource != null) _sfxSource.mute = muted;
            if (_keepAliveSource != null) _keepAliveSource.mute = muted;
        }

        /// <summary>Authentic dry wooden Carrom coin click on every UI touch (debounced 45ms so button down+click don't double-fire).</summary>
        public void PlayTap()
        {
            if (Time.unscaledTime - _lastTapTime < 0.045f) return;
            _lastTapTime = Time.unscaledTime;
            PlayCue(CueTap, _woodCoinTapClip, 0.92f, UnityEngine.Random.Range(0.95f, 1.07f));
        }

        /// <summary>Fine boric-powder acrylic glide whisper when sliding the striker along the baseline.</summary>
        public void PlaySlidePowder()
        {
            if (Time.unscaledTime - _lastPowderTime < 0.070f) return;
            _lastPowderTime = Time.unscaledTime;
            PlayCue(CuePowderSlide, _powderSlideClip, 0.55f, UnityEngine.Random.Range(0.92f, 1.12f));
        }

        /// <summary>Soft tactile wooden tick when stretching the pull-back power ring.</summary>
        public void PlayAimTension(float power01)
        {
            if (Time.unscaledTime - _lastAimTickTime < 0.085f) return;
            _lastAimTickTime = Time.unscaledTime;
            PlayCue(CueAimTick, _aimDrawTickClip, Mathf.Lerp(0.32f, 0.58f, power01), Mathf.Lerp(0.86f, 1.26f, power01));
        }

        /// <summary>Crisp fingernail flick snap against the heavy acrylic striker on shot release.</summary>
        public void PlayStrikerFlick(float power01)
        {
            PlayCue(CueStrikerFlick, _strikerFlickClip, Mathf.Lerp(0.60f, 0.98f, power01), Mathf.Lerp(0.90f, 1.14f, power01));
        }

        /// <summary>Sharp acrylic-on-boxwood Carrom coin collision with hollow birch board body resonance.</summary>
        public void PlayClack(float intensity01)
        {
            if (Time.unscaledTime - _lastClackTime < 0.028f) return;
            _lastClackTime = Time.unscaledTime;
            PlayCue(CueClack, _clackClip, Mathf.Lerp(0.45f, 1.0f, intensity01), Mathf.Lerp(0.91f, 1.14f, intensity01));
        }

        /// <summary>Deep warm rosewood frame cushion rebound knock.</summary>
        public void PlayCushion(float intensity01)
        {
            if (Time.unscaledTime - _lastCushionTime < 0.036f) return;
            _lastCushionTime = Time.unscaledTime;
            PlayCue(CueCushion, _cushionClip, Mathf.Lerp(0.42f, 0.94f, intensity01), Mathf.Lerp(0.88f, 1.08f, intensity01));
        }

        /// <summary>Authentic braided cotton corner net swish + triple wooden coin pocket rattle.</summary>
        public void PlayPocket() => PlayCue(CuePocket, _pocketClip, 0.98f, UnityEngine.Random.Range(0.96f, 1.05f));

        /// <summary>Warm acoustic santoor & brass bell triad on Crimson Queen pocket / cover.</summary>
        public void PlayQueenChime() => PlayCue(CueQueen, _queenClip, 0.95f, 1.0f);

        /// <summary>Low double rosewood knuckle knock on striker foul.</summary>
        public void PlayFoul() => PlayCue(CueFoul, _foulClip, 0.92f, 1.0f);

        /// <summary>Brass clasp unlatch + warm wooden coin cascade when opening a Club Kit Box.</summary>
        public void PlayChestSparkle() => PlayCue(CueKitBox, _kitBoxClip, 0.94f, 1.0f);

        /// <summary>Festive Carrom Club board-clear acoustic chord.</summary>
        public void PlayVictory() => PlayCue(CueVictory, _victoryClip, 0.98f, 1.0f);

        private void PlayCue(int cueId, AudioClip nativeClip, float volume, float pitch)
        {
            if (Muted) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            CarromPlayWebSfx(cueId, volume, pitch);
#else
            if (nativeClip == null || _sfxSource == null) return;
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(nativeClip, volume);
#endif
        }

        private static float PseudoNoise(int index)
        {
            uint n = (uint)(index * 1664525 + 1013904223);
            n ^= n >> 13;
            n *= 1274126177u;
            return ((n & 0xFFFFu) / 32768f) - 1f;
        }

        private static AudioClip BuildWoodCoinTapClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.115f);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float click = (Mathf.Sin(2f * Mathf.PI * 1520f * t) * 0.56f
                             + Mathf.Sin(2f * Mathf.PI * 2940f * t) * 0.28f
                             + PseudoNoise(i) * 0.18f) * Mathf.Exp(-t * 62f);
                float woodBody = Mathf.Sin(2f * Mathf.PI * 335f * t) * Mathf.Exp(-t * 32f) * 0.48f;
                data[i] = Mathf.Clamp((click + woodBody) * 0.98f, -1f, 1f);
            }
            var clip = AudioClip.Create("sfx_carrom_wood_tap", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildPowderSlideClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.105f);
            float[] data = new float[len];
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Sin(Mathf.PI * (t / 0.105f));
                float raw = PseudoNoise(i + 7919);
                lp = lp * 0.72f + raw * 0.28f;
                float band = raw - lp;
                data[i] = Mathf.Clamp(band * env * 0.52f, -1f, 1f);
            }
            var clip = AudioClip.Create("sfx_carrom_powder_slide", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildAimDrawTickClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.065f);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 78f);
                float s = Mathf.Sin(2f * Mathf.PI * 1220f * t) * 0.58f
                        + Mathf.Sin(2f * Mathf.PI * 390f * t) * 0.36f;
                data[i] = Mathf.Clamp(s * env * 0.75f, -1f, 1f);
            }
            var clip = AudioClip.Create("sfx_carrom_aim_tick", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildStrikerFlickClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.145f);
            float[] data = new float[len];
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float snap = (Mathf.Sin(2f * Mathf.PI * 2280f * t) * 0.52f
                            + Mathf.Sin(2f * Mathf.PI * 4100f * t) * 0.26f
                            + PseudoNoise(i + 31) * 0.26f) * Mathf.Exp(-t * 72f);
                float body = Mathf.Sin(2f * Mathf.PI * 420f * t) * Mathf.Exp(-t * 36f) * 0.46f;
                float raw = PseudoNoise(i + 4099);
                lp = lp * 0.76f + raw * 0.24f;
                float glide = (raw - lp) * Mathf.Exp(-t * 24f) * 0.22f;
                data[i] = Mathf.Clamp((snap + body + glide) * 0.98f, -1f, 1f);
            }
            var clip = AudioClip.Create("sfx_carrom_flick", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildClackClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.145f);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float sharp = (Mathf.Sin(2f * Mathf.PI * 1940f * t) * 0.52f
                             + Mathf.Sin(2f * Mathf.PI * 3620f * t) * 0.30f
                             + PseudoNoise(i + 97) * 0.22f) * Mathf.Exp(-t * 60f);
                float plyRes = (Mathf.Sin(2f * Mathf.PI * 515f * t) * 0.34f
                              + Mathf.Sin(2f * Mathf.PI * 265f * t) * 0.28f) * Mathf.Exp(-t * 28f);
                data[i] = Mathf.Clamp((sharp + plyRes) * 0.98f, -1f, 1f);
            }
            var clip = AudioClip.Create("sfx_carrom_clack", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildCushionClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.155f);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float thud = (Mathf.Sin(2f * Mathf.PI * 185f * t) * 0.68f
                            + Mathf.Sin(2f * Mathf.PI * 395f * t) * 0.30f) * Mathf.Exp(-t * 28f);
                float slap = PseudoNoise(i + 503) * Mathf.Exp(-t * 90f) * 0.24f;
                data[i] = Mathf.Clamp((thud + slap) * 0.96f, -1f, 1f);
            }
            var clip = AudioClip.Create("sfx_carrom_cushion", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildPocketClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.29f);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float netSwish = PseudoNoise(i + 1231) * Mathf.Exp(-t * 26f) * 0.20f;
                float drop1 = (Mathf.Sin(2f * Mathf.PI * 350f * t) * 0.50f
                             + Mathf.Sin(2f * Mathf.PI * 1420f * t) * 0.32f) * Mathf.Exp(-t * 34f);
                float drop2 = 0f;
                if (t > 0.075f)
                {
                    float lt = t - 0.075f;
                    drop2 = (Mathf.Sin(2f * Mathf.PI * 270f * lt) * 0.46f
                           + Mathf.Sin(2f * Mathf.PI * 1180f * lt) * 0.28f) * Mathf.Exp(-lt * 32f);
                }
                float drop3 = 0f;
                if (t > 0.145f)
                {
                    float lt2 = t - 0.145f;
                    drop3 = Mathf.Sin(2f * Mathf.PI * 205f * lt2) * Mathf.Exp(-lt2 * 28f) * 0.34f;
                }
                data[i] = Mathf.Clamp((netSwish + drop1 + drop2 + drop3) * 0.96f, -1f, 1f);
            }
            var clip = AudioClip.Create("sfx_carrom_pocket", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildFoulClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.29f);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float k1 = Mathf.Sin(2f * Mathf.PI * 192f * t) * Mathf.Exp(-t * 28f) * 0.72f;
                float k2 = 0f;
                if (t > 0.115f)
                {
                    float lt = t - 0.115f;
                    k2 = Mathf.Sin(2f * Mathf.PI * 148f * lt) * Mathf.Exp(-lt * 24f) * 0.72f;
                }
                data[i] = Mathf.Clamp(k1 + k2, -1f, 1f);
            }
            var clip = AudioClip.Create("sfx_carrom_foul", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildSantoorQueenClip()
        {
            float[] notes = { 587.33f, 739.99f, 880.00f, 1174.66f };
            return BuildPluckedAcousticChord(notes, 0.56f, 0.34f, "sfx_carrom_queen");
        }

        private static AudioClip BuildKitBoxOpenClip()
        {
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f };
            return BuildPluckedAcousticChord(notes, 0.52f, 0.32f, "sfx_carrom_kitbox");
        }

        private static AudioClip BuildClubVictoryClip()
        {
            float[] notes = { 523.25f, 659.25f, 783.99f, 987.77f, 1046.50f, 1318.51f };
            return BuildPluckedAcousticChord(notes, 0.82f, 0.28f, "sfx_carrom_victory");
        }

        private static AudioClip BuildPluckedAcousticChord(float[] freqs, float durationSec, float gain, string clipName)
        {
            const int sr = 44100;
            int len = (int)(sr * durationSec);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float sum = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    float delay = k * 0.055f;
                    if (t < delay) continue;
                    float lt = t - delay;
                    float env = Mathf.Exp(-lt * 5.4f);
                    float attack = Mathf.Exp(-lt * 36f);
                    float note = Mathf.Sin(2f * Mathf.PI * freqs[k] * lt) * env
                               + Mathf.Sin(2f * Mathf.PI * freqs[k] * 2f * lt) * env * 0.34f
                               + Mathf.Sin(2f * Mathf.PI * freqs[k] * 3f * lt) * attack * 0.22f;
                    sum += note;
                }
                data[i] = Mathf.Clamp(sum * gain, -1f, 1f);
            }
            var clip = AudioClip.Create(clipName, len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
