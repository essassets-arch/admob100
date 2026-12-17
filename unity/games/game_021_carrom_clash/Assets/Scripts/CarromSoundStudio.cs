using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Emperor.CarromClash
{
    /// <summary>
    /// Studio-Mastered Multi-Velocity Carrom Club Audio, Spoken Regional Voice Memes & Haptics Engine.
    /// Includes all 18 foley WAVs (including physical wheel pin clack & Royal coin-fly clink) PLUS 6 real spoken
    /// Gujarati/Hindi/Indian voice meme clips ("Rani to Pappa ni!", "Wah Ustad!", "Striker Gayo!", etc.).
    /// </summary>
    public class CarromSoundStudio : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void CarromUnlockWebAudio();
        [DllImport("__Internal")] private static extern void CarromPlayWebSfx(int cueId, float volume, float pitch);
        [DllImport("__Internal")] private static extern void CarromPlayWebVoiceMeme(string clipId, float volume);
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
        private const int CueWheelTick = 11;
        private const int CueCoinClink = 12;

        private AudioSource _uiSource;
        private AudioSource _foleySource;
        private AudioSource _voiceSource;
        private AudioSource _ambienceSource;

        private AudioClip _uiWoodTap;
        private AudioClip _powderSlide;
        private AudioClip _aimTick;
        private AudioClip _strikerFlick;
        private AudioClip _clackSoft;
        private AudioClip _clackMid;
        private AudioClip _clackHard;
        private AudioClip _cushionSoft;
        private AudioClip _cushionHard;
        private AudioClip _pocket1;
        private AudioClip _pocket2;
        private AudioClip _queenSantoor;
        private AudioClip _foulKnock;
        private AudioClip _kitBoxOpen;
        private AudioClip _victoryClub;
        private AudioClip _wheelTick;
        private AudioClip _coinClink;
        private AudioClip _loungeAmbience;

        private readonly Dictionary<string, AudioClip> _voiceMemes = new Dictionary<string, AudioClip>();

        private float _lastTapTime = -10f;
        private float _lastPowderTime = -10f;
        private float _lastAimTickTime = -10f;
        private float _lastClackTime = -10f;
        private float _lastCushionTime = -10f;
        private int _pocketAlt = 0;
        private bool _inMatch = false;
        private float _targetAmbVol = 0.14f;

        public bool Muted { get; private set; }
        public bool MusicMuted { get; private set; }
        public bool VibrationMuted { get; private set; }
        public bool AmbienceEnabled { get; private set; } = true;

        private void Awake()
        {
            _uiSource = gameObject.GetComponent<AudioSource>();
            if (_uiSource == null) _uiSource = gameObject.AddComponent<AudioSource>();
            ConfigureSource(_uiSource);

            _foleySource = gameObject.AddComponent<AudioSource>();
            ConfigureSource(_foleySource);

            _voiceSource = gameObject.AddComponent<AudioSource>();
            ConfigureSource(_voiceSource);

            _ambienceSource = gameObject.AddComponent<AudioSource>();
            ConfigureSource(_ambienceSource);
            _ambienceSource.loop = true;
            _ambienceSource.volume = 0f;

            LoadStudioWavLibrary();

            if (_loungeAmbience != null)
            {
                _ambienceSource.clip = _loungeAmbience;
#if !UNITY_WEBGL || UNITY_EDITOR
                if (_ambienceSource.clip.loadState == AudioDataLoadState.Unloaded)
                {
                    _ambienceSource.clip.LoadAudioData();
                }
                _ambienceSource.Play();
#endif
            }
        }

        private System.Collections.IEnumerator Start()
        {
            // Stagger decoding the remaining SFX & meme clips across frames instead of blocking Awake on boot
            foreach (AudioClip c in _deferredWarmClips)
            {
                if (c != null && c.loadState == AudioDataLoadState.Unloaded)
                {
                    c.LoadAudioData();
                    yield return null;
                }
            }
            _deferredWarmClips.Clear();
        }

        private static void ConfigureSource(AudioSource src)
        {
            src.playOnAwake = false;
            src.spatialBlend = 0f;
        }

        private readonly System.Collections.Generic.List<AudioClip> _deferredWarmClips = new System.Collections.Generic.List<AudioClip>(24);

        private void LoadStudioWavLibrary()
        {
            _uiWoodTap = LoadClip("Audio/sfx_ui_wood_tap", immediate: true);
            _powderSlide = LoadClip("Audio/sfx_powder_slide", immediate: false);
            _aimTick = LoadClip("Audio/sfx_aim_tick", immediate: false);
            _strikerFlick = LoadClip("Audio/sfx_striker_flick", immediate: true);
            _clackSoft = LoadClip("Audio/sfx_clack_soft", immediate: false);
            _clackMid = LoadClip("Audio/sfx_clack_mid", immediate: false);
            _clackHard = LoadClip("Audio/sfx_clack_hard", immediate: false);
            _cushionSoft = LoadClip("Audio/sfx_rail_cushion_soft", immediate: false);
            _cushionHard = LoadClip("Audio/sfx_rail_cushion_hard", immediate: false);
            _pocket1 = LoadClip("Audio/sfx_pocket_drop_1", immediate: false);
            _pocket2 = LoadClip("Audio/sfx_pocket_drop_2", immediate: false);
            _queenSantoor = LoadClip("Audio/sfx_queen_santoor", immediate: false);
            _foulKnock = LoadClip("Audio/sfx_foul_knock", immediate: false);
            _kitBoxOpen = LoadClip("Audio/sfx_kitbox_open", immediate: false);
            _victoryClub = LoadClip("Audio/sfx_victory_club", immediate: false);
            _wheelTick = LoadClip("Audio/sfx_wheel_tick", immediate: false);
            _coinClink = LoadClip("Audio/sfx_coin_fly_clink", immediate: false);
            _loungeAmbience = LoadClip("Audio/amb_club_lounge_loop", immediate: false);

            string[] memeIds =
            {
                "meme_rani_to_pappa_ni",
                "meme_wah_ustad",
                "meme_striker_gayo",
                "meme_jordaar_shot",
                "meme_chai_lao",
                "meme_cover_pakku"
            };
            for (int i = 0; i < memeIds.Length; i++)
            {
                AudioClip clip = LoadClip("Audio/Memes/" + memeIds[i], immediate: false);
                if (clip != null) _voiceMemes[memeIds[i]] = clip;
            }
        }

        private AudioClip LoadClip(string resourcePath, bool immediate)
        {
            AudioClip clip = Resources.Load<AudioClip>(resourcePath);
            if (clip != null && clip.loadState == AudioDataLoadState.Unloaded)
            {
                if (immediate) clip.LoadAudioData();
                else _deferredWarmClips.Add(clip);
            }
            return clip;
        }

        private void Update()
        {
            if (_ambienceSource == null) return;
            float desired = (MusicMuted || !AmbienceEnabled || _inMatch) ? 0f : _targetAmbVol;
            if (Mathf.Abs(_ambienceSource.volume - desired) > 0.002f)
            {
                _ambienceSource.volume = Mathf.MoveTowards(_ambienceSource.volume, desired, Time.unscaledDeltaTime * 0.45f);
            }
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
            if (_uiSource != null) _uiSource.mute = muted;
            if (_foleySource != null) _foleySource.mute = muted;
            if (_voiceSource != null) _voiceSource.mute = muted;
        }

        public void SetMusicMuted(bool muted)
        {
            MusicMuted = muted;
            if (_ambienceSource != null) _ambienceSource.mute = muted;
        }

        public void SetVibrationMuted(bool muted)
        {
            VibrationMuted = muted;
        }

        public void SetAudioSettings(bool sfxMuted, bool musicMuted, bool vibrationMuted)
        {
            SetMuted(sfxMuted);
            SetMusicMuted(musicMuted);
            SetVibrationMuted(vibrationMuted);
        }

        public void PlayMatchmakingTick()
        {
            PlayCue(_uiSource, CueWheelTick, _wheelTick ?? _aimTick, 0.45f, Random.Range(1.06f, 1.24f));
        }

        public void PlayMatchLocked()
        {
            PlayCue(_uiSource, CueQueen, _queenSantoor ?? _kitBoxOpen, 0.88f, 1.08f);
            TriggerHaptic(2);
        }

        public void PlayTimerHeartbeat(int secondsLeft, bool urgentSubTick = false)
        {
            // Unmistakable rhythmic "tick-tick-tick" shot-clock countdown (louder & higher pitch in final 3s!)
            float basePitch = secondsLeft <= 2 ? 1.38f : secondsLeft <= 4 ? 1.20f : 1.04f;
            float pitch = urgentSubTick ? basePitch * 1.12f : basePitch;
            float vol = secondsLeft <= 3 ? 0.96f : 0.82f;
            AudioClip primaryTick = _wheelTick ?? _uiWoodTap ?? _aimTick;
            PlayCue(_uiSource, CueWheelTick, primaryTick, vol, pitch);
            if (secondsLeft <= 3)
            {
                PlayCue(_foleySource, CueTap, _uiWoodTap ?? _aimTick, 0.55f, pitch * 0.92f);
                TriggerHaptic(secondsLeft <= 2 ? 2 : 1);
            }
        }

        public void SetInMatch(bool inMatch)
        {
            _inMatch = inMatch;
        }

        public void PlayTap()
        {
            if (Time.unscaledTime - _lastTapTime < 0.045f) return;
            _lastTapTime = Time.unscaledTime;
            PlayCue(_uiSource, CueTap, _uiWoodTap, 0.72f, Random.Range(0.96f, 1.05f));
        }

        public void PlaySlidePowder()
        {
            if (Time.unscaledTime - _lastPowderTime < 0.070f) return;
            _lastPowderTime = Time.unscaledTime;
            PlayCue(_foleySource, CuePowderSlide, _powderSlide, 0.44f, Random.Range(0.94f, 1.09f));
        }

        public void PlayTurnPassGlide()
        {
            PlayCue(_foleySource, CuePowderSlide, _powderSlide, 0.50f, Random.Range(0.88f, 1.02f));
        }

        public void PlayAimTension(float power01)
        {
            if (Time.unscaledTime - _lastAimTickTime < 0.090f) return;
            _lastAimTickTime = Time.unscaledTime;
            PlayCue(_foleySource, CueAimTick, _aimTick, Mathf.Lerp(0.24f, 0.48f, power01), Mathf.Lerp(0.90f, 1.18f, power01));
        }

        public void PlayStrikerFlick(float power01)
        {
            PlayCue(_foleySource, CueStrikerFlick, _strikerFlick, Mathf.Lerp(0.56f, 0.92f, power01), Mathf.Lerp(0.92f, 1.10f, power01));
            if (power01 > 0.55f) TriggerHaptic(1);
        }

        public void PlayPowderSprinkle()
        {
            PlayCue(_foleySource, CuePowderSlide, _powderSlide, 0.92f, 1.18f);
            PlayCue(_uiSource, CueAimTick, _aimTick, 0.42f, 1.32f);
            TriggerHaptic(1);
        }

        public void PlayPowerShotLaunch()
        {
            PlayCue(_foleySource, CueStrikerFlick, _strikerFlick, 1.0f, 0.80f);
            PlayCue(_uiSource, CueClack, _clackHard ?? _clackMid, 0.92f, 0.84f);
            TriggerHaptic(2);
        }

        public void PlayClack(float intensity01)
        {
            if (Time.unscaledTime - _lastClackTime < 0.026f) return;
            _lastClackTime = Time.unscaledTime;
            AudioClip chosen = intensity01 >= 0.72f ? _clackHard : intensity01 >= 0.34f ? _clackMid : _clackSoft;
            PlayCue(_foleySource, CueClack, chosen ?? _clackMid, Mathf.Lerp(0.48f, 1.0f, intensity01), Mathf.Lerp(0.92f, 1.14f, intensity01));
            if (intensity01 > 0.70f) TriggerHaptic(2);
        }

        public void PlayCushion(float intensity01)
        {
            if (Time.unscaledTime - _lastCushionTime < 0.036f) return;
            _lastCushionTime = Time.unscaledTime;
            AudioClip chosen = intensity01 >= 0.52f ? _cushionHard : _cushionSoft;
            PlayCue(_foleySource, CueCushion, chosen ?? _cushionHard, Mathf.Lerp(0.44f, 0.95f, intensity01), Mathf.Lerp(0.88f, 1.08f, intensity01));
        }

        public void PlayPocket()
        {
            _pocketAlt = (_pocketAlt + 1) & 1;
            AudioClip chosen = _pocketAlt == 0 ? _pocket1 : _pocket2;
            PlayCue(_foleySource, CuePocket, chosen ?? _pocket1, 0.98f, Random.Range(0.96f, 1.05f));
            TriggerHaptic(1);
        }

        public void PlayQueenChime()
        {
            PlayCue(_uiSource, CueQueen, _queenSantoor, 0.96f, 1.0f);
            TriggerHaptic(2);
        }

        public void PlayFoul()
        {
            PlayCue(_foleySource, CueFoul, _foulKnock, 0.94f, 1.0f);
            TriggerHaptic(2);
        }

        public void PlayChestSparkle()
        {
            PlayCue(_uiSource, CueKitBox, _kitBoxOpen, 0.94f, 1.0f);
            TriggerHaptic(1);
        }

        public void PlayVictory()
        {
            PlayCue(_uiSource, CueVictory, _victoryClub, 0.98f, 1.0f);
            TriggerHaptic(2);
        }

        public void PlayWheelTick(float pitch = 1.0f)
        {
            PlayCue(_uiSource, CueWheelTick, _wheelTick ?? _aimTick, 0.88f, Mathf.Clamp(pitch, 0.82f, 1.32f));
            TriggerHaptic(1);
        }

        public void PlayCoinClink(float pitch = 1.0f)
        {
            PlayCue(_uiSource, CueCoinClink, _coinClink ?? _kitBoxOpen, 0.82f, Mathf.Clamp(pitch, 0.90f, 1.35f));
        }

        public static string ResolveVoiceMemeId(string rawClipId)
        {
            if (string.IsNullOrWhiteSpace(rawClipId)) return "meme_rani_to_pappa_ni";
            return rawClipId switch
            {
                "meme_rani_to_pappa_ni" or "carrom_queen_cover" or "rani_to_pappa_ni" or "clip_guj_rani_pappa_01" => "meme_rani_to_pappa_ni",
                "meme_wah_ustad" or "carrom_wah_ustad" or "clip_hin_ustad_shot_02" => "meme_wah_ustad",
                "meme_striker_gayo" or "carrom_arre_foul" => "meme_striker_gayo",
                "meme_jordaar_shot" or "carrom_jordaar" => "meme_jordaar_shot",
                "meme_chai_lao" or "carrom_chai_break" => "meme_chai_lao",
                "meme_cover_pakku" or "carrom_well_played" => "meme_cover_pakku",
                _ => rawClipId
            };
        }

        public void PlayVoiceMeme(string rawClipId)
        {
            if (Muted) return;
            string clipId = ResolveVoiceMemeId(rawClipId);
            // Instant Studio Soundboard Stingers (expands soundboard to 12 crisp playable audio reactions!)
            switch (clipId)
            {
                case "sfx_sniper_shot":
                    PlayCue(_foleySource, CueClack, _clackHard ?? _clackMid, 0.96f, 1.24f);
                    TriggerHaptic(1);
                    return;
                case "sfx_oops_foul":
                    PlayFoul();
                    return;
                case "sfx_clutch_queen":
                    PlayQueenChime();
                    return;
                case "sfx_royal_fanfare":
                    PlayVictory();
                    return;
                case "sfx_coin_rain":
                    PlayCoinClink(1.18f);
                    PlayChestSparkle();
                    return;
                case "sfx_powder_flex":
                    PlayPowderSprinkle();
                    return;
            }
            TriggerHaptic(1);
#if UNITY_WEBGL && !UNITY_EDITOR
            CarromPlayWebVoiceMeme(clipId, 1.0f);
#else
            if (_voiceSource == null) return;
            if (!_voiceMemes.TryGetValue(clipId, out AudioClip clip) || clip == null)
            {
                clip = LoadClip("Audio/Memes/" + clipId, immediate: true);
                if (clip != null) _voiceMemes[clipId] = clip;
            }
            if (clip == null) return;
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            _voiceSource.Stop();
            _voiceSource.pitch = 1.0f;
            _voiceSource.PlayOneShot(clip, 1.0f);
#endif
        }

        /// <summary>
        /// Streams an Admin-Managed Studio Voice Pack clip from HTTPS CDN and caches it locally on disk.
        /// Zero Play Store app updates required when Super Admin uploads new studio MP3/OGG packs!
        /// </summary>
        public void PlayAdminCdnVoiceClip(string clipId, string cdnUrl)
        {
            if (Muted || string.IsNullOrEmpty(clipId) || string.IsNullOrEmpty(cdnUrl)) return;
#if !UNITY_WEBGL || UNITY_EDITOR
            if (_voiceMemes.TryGetValue(clipId, out AudioClip cached) && cached != null)
            {
                if (_voiceSource != null) { _voiceSource.Stop(); _voiceSource.PlayOneShot(cached, 1.0f); }
                return;
            }
            StartCoroutine(FetchAndPlayAdminVoiceRoutine(clipId, cdnUrl));
#endif
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        private System.Collections.IEnumerator FetchAndPlayAdminVoiceRoutine(string clipId, string cdnUrl)
        {
            AudioType audioType = cdnUrl.EndsWith(".ogg", System.StringComparison.OrdinalIgnoreCase) ? AudioType.OGGVORBIS : AudioType.MPEG;
            using (var req = UnityEngine.Networking.UnityWebRequestMultimedia.GetAudioClip(cdnUrl, audioType))
            {
                req.timeout = 8;
                yield return req.SendWebRequest();
                if (req.result != UnityEngine.Networking.UnityWebRequest.Result.Success) yield break;
                AudioClip clip = UnityEngine.Networking.DownloadHandlerAudioClip.GetContent(req);
                if (clip == null) yield break;
                _voiceMemes[clipId] = clip;
                if (!Muted && _voiceSource != null)
                {
                    _voiceSource.Stop();
                    _voiceSource.PlayOneShot(clip, 1.0f);
                }
            }
        }
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _cachedVibrator;
        private bool _vibratorLookedUp;
#endif

        public void TriggerHaptic(int strength)
        {
            if (VibrationMuted) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (!_vibratorLookedUp)
                {
                    _vibratorLookedUp = true;
                    using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                    {
                        if (activity != null)
                        {
                            _cachedVibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                        }
                    }
                }
                if (_cachedVibrator != null)
                {
                    long ms = strength >= 2 ? 24L : 11L;
                    _cachedVibrator.Call("vibrate", ms);
                }
            }
            catch
            {
                _cachedVibrator = null;
                _vibratorLookedUp = false;
            }
#endif
        }

        private void OnDestroy()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { _cachedVibrator?.Dispose(); } catch { }
            _cachedVibrator = null;
#endif
        }

        private void PlayCue(AudioSource target, int cueId, AudioClip wavClip, float volume, float pitch)
        {
            if (Muted) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            CarromPlayWebSfx(cueId, volume, pitch);
#else
            if (wavClip == null || target == null) return;
            if (wavClip.loadState == AudioDataLoadState.Unloaded) wavClip.LoadAudioData();
            if (wavClip.loadState != AudioDataLoadState.Loaded) return;
            target.pitch = Mathf.Clamp(pitch, 0.65f, 1.45f);
            target.PlayOneShot(wavClip, Mathf.Clamp01(volume));
#endif
        }
    }
}
