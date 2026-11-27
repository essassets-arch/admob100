using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Emperor.NonogramDuel
{
    public enum MusicMood
    {
        Silent = 0,
        Lobby = 1,
        SagaFocus = 2,
        DuelLive = 3,
        DuelClimax = 4
    }

    /// <summary>
    /// Dual-Deck Adaptive Background Music Director for InkClash.
    /// Smoothly crossfades bespoke looping Kyoto Lobby, Cozy Saga Focus, Live 1v1 PvP, and Final-20s/70%
    /// Climax soundtracks with automatic -5 dB ducking when Character Voices or the InkClash Brand Chime play!
    /// </summary>
    public class AdaptiveMusicDirector : MonoBehaviour
    {
        public static AdaptiveMusicDirector Instance { get; private set; }

        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.42f;
        private AudioSource _deckA;
        private AudioSource _deckB;
        private bool _usingDeckA = true;
        private float _duckMultiplier = 1f;
        private Coroutine _fadeCo;
        private Coroutine _duckCo;
        private readonly Dictionary<MusicMood, AudioClip> _tracks = new Dictionary<MusicMood, AudioClip>();

        public MusicMood CurrentMood { get; private set; } = MusicMood.Silent;
        public float MusicVolume => musicVolume;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _deckA = CreateLoopDeck("BgmDeckA");
            _deckB = CreateLoopDeck("BgmDeckB");

            LoadTrack(MusicMood.Lobby, "Audio/bgm_lobby_kyoto");
            LoadTrack(MusicMood.SagaFocus, "Audio/bgm_saga_focus");
            LoadTrack(MusicMood.DuelLive, "Audio/bgm_duel_live");
            LoadTrack(MusicMood.DuelClimax, "Audio/bgm_duel_climax");
        }

        private AudioSource CreateLoopDeck(string label)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        private void LoadTrack(MusicMood mood, string resourcePath)
        {
            var clip = Resources.Load<AudioClip>(resourcePath);
            if (clip != null)
            {
                if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
                _tracks[mood] = clip;
            }
        }

        public AudioMixerGroup OutputMixerGroup { get; private set; }

        public void SetMixerGroup(AudioMixerGroup group)
        {
            OutputMixerGroup = group;
            if (_deckA != null) _deckA.outputAudioMixerGroup = group;
            if (_deckB != null) _deckB.outputAudioMixerGroup = group;
        }

        public void SetMusicVolume(float volume01)
        {
            musicVolume = Mathf.Clamp01(volume01);
            var active = _usingDeckA ? _deckA : _deckB;
            if (active != null && active.isPlaying)
            {
                active.volume = musicVolume * _duckMultiplier;
            }
        }

        public void TransitionTo(MusicMood mood, float crossfadeSec = 0.75f)
        {
            if (mood == CurrentMood) return;
            CurrentMood = mood;

            if (mood == MusicMood.Silent || !_tracks.TryGetValue(mood, out var nextClip) || nextClip == null)
            {
                if (_fadeCo != null) StopCoroutine(_fadeCo);
                _fadeCo = StartCoroutine(FadeOutAll(crossfadeSec));
                return;
            }

            if (nextClip.loadState == AudioDataLoadState.Unloaded) nextClip.LoadAudioData();
            if (nextClip.loadState != AudioDataLoadState.Loaded) return;

            AudioSource incoming = _usingDeckA ? _deckB : _deckA;
            AudioSource outgoing = _usingDeckA ? _deckA : _deckB;
            _usingDeckA = !_usingDeckA;

            incoming.clip = nextClip;
            incoming.volume = 0f;
            incoming.Play();

            if (_fadeCo != null) StopCoroutine(_fadeCo);
            _fadeCo = StartCoroutine(CrossfadeRoutine(incoming, outgoing, crossfadeSec));
        }

        /// <summary>
        /// Automatically ducks BGM by -5 dB while Signature Brand Chime or Character Voice plays.
        /// </summary>
        public void DuckBriefly(float holdSec = 0.9f)
        {
            if (!isActiveAndEnabled) return;
            if (_duckCo != null) StopCoroutine(_duckCo);
            _duckCo = StartCoroutine(DuckRoutine(holdSec));
        }

        private IEnumerator CrossfadeRoutine(AudioSource incoming, AudioSource outgoing, float dur)
        {
            float startOut = outgoing != null ? outgoing.volume : 0f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / Mathf.Max(0.05f, dur));
                if (incoming != null) incoming.volume = musicVolume * _duckMultiplier * u;
                if (outgoing != null) outgoing.volume = startOut * (1f - u);
                yield return null;
            }
            if (incoming != null) incoming.volume = musicVolume * _duckMultiplier;
            if (outgoing != null) { outgoing.volume = 0f; outgoing.Stop(); }
        }

        private IEnumerator FadeOutAll(float dur)
        {
            float a0 = _deckA != null ? _deckA.volume : 0f;
            float b0 = _deckB != null ? _deckB.volume : 0f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = 1f - Mathf.Clamp01(t / Mathf.Max(0.05f, dur));
                if (_deckA != null) _deckA.volume = a0 * u;
                if (_deckB != null) _deckB.volume = b0 * u;
                yield return null;
            }
            if (_deckA != null) _deckA.Stop();
            if (_deckB != null) _deckB.Stop();
        }

        private IEnumerator DuckRoutine(float holdSec)
        {
            _duckMultiplier = 0.56f; // -5 dB
            ApplyActiveDeckVolume();
            yield return new WaitForSecondsRealtime(holdSec);
            _duckMultiplier = 1f;
            ApplyActiveDeckVolume();
        }

        private void ApplyActiveDeckVolume()
        {
            var active = _usingDeckA ? _deckA : _deckB;
            if (active != null && active.isPlaying) active.volume = musicVolume * _duckMultiplier;
        }
    }
}
