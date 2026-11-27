using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// InkClash Branded Sonic Identity & 30-Cue Tactile Studio Audio Engine routed through
    /// `Assets/Audio/StudioAudioMixer.mixer` (`Master` -> `BrandAndUI`, `GameplayFoley`, `CharacterVoice`, `AmbientMusic`).
    /// Applies both AudioMixer dB bus attenuation AND per-source linear scaling so mute/volume settings
    /// behave 100% deterministically across iOS, Android, Editor, and WebGL Safari.
    /// </summary>
    public class NonogramSoundStudio : MonoBehaviour
    {
        public static NonogramSoundStudio Instance { get; private set; }

        [Header("Studio Audio Mixer (Master -> BrandAndUI / GameplayFoley / CharacterVoice / AmbientMusic)")]
        [SerializeField] private AudioMixer studioMixer;
        [SerializeField] private float masterVolume = 0.92f;
        [SerializeField] private float sfxVolume = 1.0f;
        [SerializeField] private float voiceVolume = 0.95f;
        [SerializeField] private float musicVolume = 0.65f;
        [SerializeField] private bool isMuted;

        private AudioSource _brandUiSource;
        private AudioSource _foleySource;
        private AudioSource _voiceSource;
        private AudioSource _ambientSource;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private static readonly float[] PentatonicPitch = { 1.0f, 1.059f, 1.122f, 1.189f, 1.26f, 1.335f, 1.498f, 1.682f, 1.888f, 2.0f };

        private static readonly HashSet<string> BrandAndUiCues = new HashSet<string>
        {
            "sfx_brand_chime", "brand_notify", "sfx_ui_pop", "sfx_daily_claim",
            "sfx_level_up", "sfx_share_snap", "sfx_emote_pop", "sfx_character_unlock",
            "sfx_victory_fanfare", "sfx_chest_rattle", "sfx_chest_burst"
        };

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

        public AudioMixer StudioMixer => studioMixer;
        public float MasterVolume => masterVolume;
        public float SfxVolume => sfxVolume;
        public float VoiceVolume => voiceVolume;
        public float MusicVolume => musicVolume;
        public bool IsMuted => isMuted;

        public void SetStudioMixer(AudioMixer mixer)
        {
            studioMixer = mixer;
            BindMixerGroups();
            ApplyMixerLevels();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _brandUiSource = GetComponent<AudioSource>();
            if (_brandUiSource == null) _brandUiSource = gameObject.AddComponent<AudioSource>();
            ConfigureChannelSource(_brandUiSource);

            _foleySource = gameObject.AddComponent<AudioSource>();
            ConfigureChannelSource(_foleySource);

            _voiceSource = gameObject.AddComponent<AudioSource>();
            ConfigureChannelSource(_voiceSource);

            _ambientSource = gameObject.AddComponent<AudioSource>();
            ConfigureChannelSource(_ambientSource);
            _ambientSource.loop = true;

            BindMixerGroups();
            ApplyMixerLevels();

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

        private static void ConfigureChannelSource(AudioSource src)
        {
            src.playOnAwake = false;
            src.spatialBlend = 0f;
        }

        private void BindMixerGroups()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // Unity WebGL WebAudio backend does not implement FMOD AudioMixer DSP routing (avoids FMOD_ERR_UNIMPLEMENTED spam)
            return;
#else
            if (studioMixer == null) return;
            AssignFirstGroup(_brandUiSource, "BrandAndUI");
            AssignFirstGroup(_foleySource, "GameplayFoley");
            AssignFirstGroup(_voiceSource, "CharacterVoice");
            AssignFirstGroup(_ambientSource, "AmbientMusic");
            var ambientGroups = studioMixer.FindMatchingGroups("AmbientMusic");
            if (ambientGroups != null && ambientGroups.Length > 0)
            {
                AdaptiveMusicDirector.Instance?.SetMixerGroup(ambientGroups[0]);
            }
#endif
        }

        private void AssignFirstGroup(AudioSource src, string groupName)
        {
            if (src == null || studioMixer == null) return;
            var groups = studioMixer.FindMatchingGroups(groupName);
            if (groups != null && groups.Length > 0)
            {
                src.outputAudioMixerGroup = groups[0];
            }
        }

        public void ApplyAudioSettings(float master, float sfx, float voice, float music, bool muted)
        {
            masterVolume = Mathf.Clamp01(master);
            sfxVolume = Mathf.Clamp01(sfx);
            voiceVolume = Mathf.Clamp01(voice);
            musicVolume = Mathf.Clamp01(music);
            isMuted = muted;
            ApplyMixerLevels();
        }

        public static float LinearToDecibels(float linear)
        {
            return linear <= 0.0001f ? -80f : Mathf.Clamp(20f * Mathf.Log10(linear), -80f, 0f);
        }

        private void ApplyMixerLevels()
        {
            float effMaster = isMuted ? 0f : masterVolume;
#if !UNITY_WEBGL || UNITY_EDITOR
            if (studioMixer != null)
            {
                studioMixer.SetFloat("MasterVol", LinearToDecibels(effMaster));
                studioMixer.SetFloat("BrandAndUIVol", LinearToDecibels(sfxVolume));
                studioMixer.SetFloat("GameplayFoleyVol", LinearToDecibels(sfxVolume));
                studioMixer.SetFloat("CharacterVoiceVol", LinearToDecibels(voiceVolume));
                studioMixer.SetFloat("AmbientMusicVol", LinearToDecibels(musicVolume));
            }
#endif
            if (_ambientSource != null)
            {
                _ambientSource.volume = UseMixerAttenuation(_ambientSource) ? 1f : (effMaster * musicVolume);
                _ambientSource.mute = isMuted;
            }
            var musicDir = AdaptiveMusicDirector.Instance;
            if (musicDir != null)
            {
#if !UNITY_WEBGL || UNITY_EDITOR
                if (studioMixer != null && musicDir.OutputMixerGroup == null)
                {
                    var ambientGroups = studioMixer.FindMatchingGroups("AmbientMusic");
                    if (ambientGroups != null && ambientGroups.Length > 0) musicDir.SetMixerGroup(ambientGroups[0]);
                }
#endif
                // Avoid double-attenuation on native builds where StudioAudioMixer already attenuates MasterVol + AmbientMusicVol
                musicDir.SetMusicVolume(UseMixerAttenuation(musicDir.OutputMixerGroup) ? (isMuted ? 0f : 1f) : (effMaster * musicVolume));
            }
        }

        private bool UseMixerAttenuation(AudioSource src)
        {
            return src != null && UseMixerAttenuation(src.outputAudioMixerGroup);
        }

        private bool UseMixerAttenuation(AudioMixerGroup group)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return false;
#else
            return studioMixer != null && group != null;
#endif
        }

        public AudioClip GetClip(string cueName) => _clips.TryGetValue(cueName, out var c) ? c : null;

        public void PlayCue(string cueName, float pitch = 1f, float volumeScale = 1f)
        {
            if (isMuted || masterVolume <= 0.001f || sfxVolume <= 0.001f) return;
            if (!_clips.TryGetValue(cueName, out var clip) || clip == null) return;
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            if (clip.loadState != AudioDataLoadState.Loaded) return; // Zero WebGL pre-decode console spam

            AudioSource target = BrandAndUiCues.Contains(cueName) ? _brandUiSource : _foleySource;
            if (target == null) return;
            target.pitch = Mathf.Clamp(pitch, 0.5f, 2.2f);
            float gain = UseMixerAttenuation(target) ? volumeScale : (masterVolume * sfxVolume * volumeScale);
            target.PlayOneShot(clip, gain);
        }

        public void PlayVoiceBark(string voiceCue, float pitchJitter = 0.04f)
        {
            if (isMuted || masterVolume <= 0.001f || voiceVolume <= 0.001f) return;
            if (_voiceSource == null || string.IsNullOrEmpty(voiceCue)) return;
            if (!_clips.TryGetValue(voiceCue, out var clip) || clip == null) return;
            if (clip.loadState != AudioDataLoadState.Loaded) return;
            AdaptiveMusicDirector.Instance?.DuckBriefly(0.95f);
            _voiceSource.pitch = 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter);
            float gain = UseMixerAttenuation(_voiceSource) ? 1f : (masterVolume * voiceVolume);
            _voiceSource.PlayOneShot(clip, gain);
        }

        public void PlayBrandChime()
        {
            AdaptiveMusicDirector.Instance?.DuckBriefly(0.85f);
            PlayCue("sfx_brand_chime", 1.0f, 1.0f);
        }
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
