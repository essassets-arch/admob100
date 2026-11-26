using System.Collections.Generic;
using UnityEngine;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// InkClash Branded Sonic Identity & 30-Cue Tactile Studio Audio Engine.
    /// Features our proprietary Snapchat-grade 3-note InkClash Brand Chime (`sfx_brand_chime`),
    /// expressive character voice barks, pentatonic combo scaling, and WebGL-clean audio preload guards.
    /// </summary>
    public class NonogramSoundStudio : MonoBehaviour
    {
        public static NonogramSoundStudio Instance { get; private set; }

        [SerializeField] private float masterVolume = 0.92f;
        private AudioSource _source;
        private AudioSource _voiceSource;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private static readonly float[] PentatonicPitch = { 1.0f, 1.059f, 1.122f, 1.189f, 1.26f, 1.335f, 1.498f, 1.682f, 1.888f, 2.0f };

        private static readonly string[] AllCueNames =
        {
            "sfx_brand_chime", "brand_notify", "sfx_char_jump", "sfx_emote_pop",
            "sfx_daily_claim", "sfx_level_up", "sfx_art_reveal", "sfx_share_snap",
            "sfx_voice_playful", "sfx_voice_mystic", "sfx_voice_noble", "sfx_voice_emperor",
            "sfx_reel_tick", "sfx_reel_whoosh", "sfx_reel_lock_left", "sfx_reel_slam_right",
            "sfx_vs_clash_gong", "sfx_countdown_go", "sfx_ink_stamp", "sfx_cross_bamboo",
            "sfx_erase_brush", "sfx_line_chime", "sfx_attack_fire", "sfx_attack_hit",
            "sfx_mistake_knock", "sfx_victory_fanfare", "sfx_chest_rattle", "sfx_chest_burst",
            "sfx_character_unlock", "sfx_ui_pop"
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _source = GetComponent<AudioSource>();
            if (_source == null) _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;

            _voiceSource = gameObject.AddComponent<AudioSource>();
            _voiceSource.playOnAwake = false;
            _voiceSource.spatialBlend = 0f;

            foreach (string cue in AllCueNames)
            {
                var clip = Resources.Load<AudioClip>($"Audio/{cue}");
                if (clip != null)
                {
                    if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
                    _clips[cue] = clip;
                }
            }
        }

        public AudioClip GetClip(string cueName) => _clips.TryGetValue(cueName, out var c) ? c : null;

        public void PlayCue(string cueName, float pitch = 1f, float volumeScale = 1f)
        {
            if (_source == null || !_clips.TryGetValue(cueName, out var clip) || clip == null) return;
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            if (clip.loadState != AudioDataLoadState.Loaded) return; // Zero WebGL pre-decode console spam
            _source.pitch = Mathf.Clamp(pitch, 0.5f, 2.2f);
            _source.PlayOneShot(clip, masterVolume * volumeScale);
        }

        public void PlayVoiceBark(string voiceCue, float pitchJitter = 0.04f)
        {
            if (_voiceSource == null || string.IsNullOrEmpty(voiceCue)) return;
            if (!_clips.TryGetValue(voiceCue, out var clip) || clip == null) return;
            if (clip.loadState != AudioDataLoadState.Loaded) return;
            _voiceSource.pitch = 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter);
            _voiceSource.PlayOneShot(clip, masterVolume * 0.95f);
        }

        public void PlayBrandChime() => PlayCue("sfx_brand_chime", 1.0f, 1.0f);
        public void PlayCharacterJump() => PlayCue("sfx_char_jump", UnityEngine.Random.Range(0.95f, 1.08f), 0.85f);
        public void PlayEmotePop() => PlayCue("sfx_emote_pop", 1.0f, 0.9f);
        public void PlayDailyClaim() => PlayCue("sfx_daily_claim", 1.0f, 1.0f);
        public void PlayLevelUp() => PlayCue("sfx_level_up", 1.0f, 1.0f);
        public void PlayArtReveal() => PlayCue("sfx_art_reveal", 1.0f, 1.0f);
        public void PlayShareSnap() => PlayCue("sfx_share_snap", 1.0f, 0.95f);

        public void PlayInkStampCombo(int comboStep)
        {
            float pitch = PentatonicPitch[Mathf.Abs(comboStep) % PentatonicPitch.Length];
            PlayCue("sfx_ink_stamp", pitch, 0.95f);
        }

        public void PlayCrossBamboo() => PlayCue("sfx_cross_bamboo", UnityEngine.Random.Range(0.95f, 1.06f), 0.85f);
        public void PlayLineChime(int chain = 0) => PlayCue("sfx_line_chime", 1f + Mathf.Min(0.28f, chain * 0.08f), 1.0f);
        public void PlayAttackFire() => PlayCue("sfx_attack_fire", 1.0f, 1.0f);
        public void PlayAttackHit() => PlayCue("sfx_attack_hit", 1.0f, 1.0f);
        public void PlayMistakeKnock() => PlayCue("sfx_mistake_knock", 1.0f, 0.95f);
        public void PlayVictoryFanfare() => PlayCue("sfx_victory_fanfare", 1.0f, 1.0f);
        public void PlayChestRattle() => PlayCue("sfx_chest_rattle", 1.0f, 0.95f);
        public void PlayChestBurst() => PlayCue("sfx_chest_burst", 1.0f, 1.0f);
        public void PlayCharacterUnlock() => PlayCue("sfx_character_unlock", 1.0f, 1.0f);
        public void PlayUiPop(float pitch = 1.0f) => PlayCue("sfx_ui_pop", pitch, 0.72f);
    }
}
