using System;
using UnityEngine;

namespace Emperor.CarromClash
{
    /// <summary>
    /// Procedural Tactile Audio Foley Synthesizer for Carrom Clash.
    /// Generates crisp acrylic-on-maple puck clacks, mahogany cushion thuds,
    /// pocket drops, Queen chimes, foul knocks, UI ceramic taps, and victory fanfare at runtime.
    /// Zero silent flat feel; works 100% offline on WebGL, Android, and iOS.
    /// </summary>
    public class CarromSoundStudio : MonoBehaviour
    {
        private AudioSource _sfxSource;
        private AudioClip _clackClip;
        private AudioClip _cushionClip;
        private AudioClip _pocketClip;
        private AudioClip _queenClip;
        private AudioClip _foulClip;
        private AudioClip _tapClip;
        private AudioClip _victoryClip;
        private AudioClip _chestClip;

        public bool Muted { get; private set; }

        private void Awake()
        {
            _sfxSource = gameObject.GetComponent<AudioSource>();
            if (_sfxSource == null) _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _clackClip = BuildClackClip();
            _cushionClip = BuildCushionClip();
            _pocketClip = BuildPocketClip();
            _queenClip = BuildChordClip(new[] { 587.33f, 880f, 1174.66f }, 0.34f, 0.32f);
            _foulClip = BuildFoulClip();
            _tapClip = BuildTapClip();
            _chestClip = BuildChordClip(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.42f, 0.28f);
            _victoryClip = BuildVictoryClip();
        }

        public void SetMuted(bool muted)
        {
            Muted = muted;
            if (_sfxSource != null) _sfxSource.mute = muted;
        }

        public void PlayTap() => PlayOne(_tapClip, 0.55f, 1.0f);
        public void PlayClack(float intensity01) => PlayOne(_clackClip, Mathf.Lerp(0.25f, 0.9f, intensity01), Mathf.Lerp(0.92f, 1.14f, intensity01));
        public void PlayCushion(float intensity01) => PlayOne(_cushionClip, Mathf.Lerp(0.2f, 0.75f, intensity01), Mathf.Lerp(0.9f, 1.08f, intensity01));
        public void PlayPocket() => PlayOne(_pocketClip, 0.85f, 1.0f);
        public void PlayQueenChime() => PlayOne(_queenClip, 0.85f, 1.0f);
        public void PlayFoul() => PlayOne(_foulClip, 0.8f, 1.0f);
        public void PlayChestSparkle() => PlayOne(_chestClip, 0.85f, 1.0f);
        public void PlayVictory() => PlayOne(_victoryClip, 0.9f, 1.0f);

        private void PlayOne(AudioClip clip, float volume, float pitch)
        {
            if (Muted || clip == null || _sfxSource == null) return;
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, volume);
        }

        private static AudioClip BuildClackClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.085f);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 68f);
                float body = Mathf.Sin(2f * Mathf.PI * 1480f * t) * 0.55f
                           + Mathf.Sin(2f * Mathf.PI * 2920f * t) * 0.30f
                           + Mathf.Sin(2f * Mathf.PI * 620f * t) * 0.15f;
                data[i] = Mathf.Clamp(body * env * 0.9f, -1f, 1f);
            }
            var clip = AudioClip.Create("sfx_carrom_clack", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildCushionClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.11f);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 42f);
                float body = Mathf.Sin(2f * Mathf.PI * 240f * t) * 0.65f
                           + Mathf.Sin(2f * Mathf.PI * 520f * t) * 0.25f;
                data[i] = Mathf.Clamp(body * env * 0.85f, -1f, 1f);
            }
            var clip = AudioClip.Create("sfx_carrom_cushion", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildPocketClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.20f);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 18f);
                float freq = Mathf.Lerp(320f, 115f, t / 0.20f);
                float s = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.7f
                        + Mathf.Sin(2f * Mathf.PI * 740f * t) * Mathf.Exp(-t * 35f) * 0.25f;
                data[i] = Mathf.Clamp(s * env * 0.85f, -1f, 1f);
            }
            var clip = AudioClip.Create("sfx_carrom_pocket", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildFoulClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.24f);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 14f);
                float f = t < 0.11f ? 220f : 165f;
                data[i] = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.65f, -1f, 1f);
            }
            var clip = AudioClip.Create("sfx_carrom_foul", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildTapClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.045f);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 110f);
                data[i] = Mathf.Sin(2f * Mathf.PI * 1100f * t) * env * 0.5f;
            }
            var clip = AudioClip.Create("sfx_ui_tap", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildChordClip(float[] freqs, float durationSec, float gain)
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
                    float delay = k * 0.045f;
                    if (t < delay) continue;
                    float lt = t - delay;
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[k] * lt) * Mathf.Exp(-lt * 7.5f);
                }
                data[i] = Mathf.Clamp(sum * gain, -1f, 1f);
            }
            var clip = AudioClip.Create("sfx_chime", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildVictoryClip()
        {
            return BuildChordClip(new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }, 0.68f, 0.24f);
        }
    }
}
