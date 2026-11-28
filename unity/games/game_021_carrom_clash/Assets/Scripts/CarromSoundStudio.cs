using System.Runtime.InteropServices;
using UnityEngine;

namespace Emperor.CarromClash
{
    /// <summary>
    /// Studio-Mastered Multi-Velocity Carrom Club Audio & Haptics Engine.
    /// Loads 16 pre-baked 44.1 kHz PCM .wav cues from Resources/Audio/ (soft/mid/hard wood clacks,
    /// soft/hard rosewood rail cushions, dual braided-net pocket rattles, boric-powder glide,
    /// wooden coin UI clicks, santoor Queen & Victory flourishes, and warm Lobby lounge ambience
    /// that softly fades out during live matches for focused table acoustics).
    /// Routes WebGL SFX through CarromWebBridge.jslib zero-latency WebAudio for instant tap-1 sound
    /// on iPhone Safari (even with Silent Switch ON) and Android Chrome, and provides native Android haptics.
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

        private AudioSource _uiSource;
        private AudioSource _foleySource;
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
        private AudioClip _loungeAmbience;

        private float _lastTapTime = -10f;
        private float _lastPowderTime = -10f;
        private float _lastAimTickTime = -10f;
        private float _lastClackTime = -10f;
        private float _lastCushionTime = -10f;
        private int _pocketAlt = 0;
        private bool _inMatch = false;
        private float _targetAmbVol = 0.22f;

        public bool Muted { get; private set; }
        public bool AmbienceEnabled { get; private set; } = true;

        private void Awake()
        {
            _uiSource = gameObject.GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
            ConfigureSource(_uiSource);

            _foleySource = gameObject.AddComponent<AudioSource>();
            ConfigureSource(_foleySource);

            _ambienceSource = gameObject.AddComponent<AudioSource>();
            ConfigureSource(_ambienceSource);
            _ambienceSource.loop = true;
            _ambienceSource.volume = 0f;

            LoadStudioWavLibrary();

            if (_loungeAmbience != null)
            {
                _ambienceSource.clip = _loungeAmbience;
#if !UNITY_WEBGL || UNITY_EDITOR
                _ambienceSource.Play();
#endif
            }
        }

        private static void ConfigureSource(AudioSource src)
        {
            src.playOnAwake = false;
            src.spatialBlend = 0f;
        }

        private void LoadStudioWavLibrary()
        {
            _uiWoodTap = LoadClip("Audio/sfx_ui_wood_tap");
            _powderSlide = LoadClip("Audio/sfx_powder_slide");
            _aimTick = LoadClip("Audio/sfx_aim_tick");
            _strikerFlick = LoadClip("Audio/sfx_striker_flick");
            _clackSoft = LoadClip("Audio/sfx_clack_soft");
            _clackMid = LoadClip("Audio/sfx_clack_mid");
            _clackHard = LoadClip("Audio/sfx_clack_hard");
            _cushionSoft = LoadClip("Audio/sfx_rail_cushion_soft");
            _cushionHard = LoadClip("Audio/sfx_rail_cushion_hard");
            _pocket1 = LoadClip("Audio/sfx_pocket_drop_1");
            _pocket2 = LoadClip("Audio/sfx_pocket_drop_2");
            _queenSantoor = LoadClip("Audio/sfx_queen_santoor");
            _foulKnock = LoadClip("Audio/sfx_foul_knock");
            _kitBoxOpen = LoadClip("Audio/sfx_kitbox_open");
            _victoryClub = LoadClip("Audio/sfx_victory_club");
            _loungeAmbience = LoadClip("Audio/amb_club_lounge_loop");
        }

        private static AudioClip LoadClip(string resourcePath)
        {
            AudioClip clip = Resources.Load<AudioClip>(resourcePath);
            if (clip != null && clip.loadState == AudioDataLoadState.Unloaded)
            {
                clip.LoadAudioData();
            }
            return clip;
        }

        private void Update()
        {
            if (_ambienceSource == null) return;
            float desired = (Muted || !AmbienceEnabled || _inMatch) ? 0f : _targetAmbVol;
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
            if (_ambienceSource != null) _ambienceSource.mute = muted;
        }

        public void SetInMatch(bool inMatch)
        {
            _inMatch = inMatch;
        }

        public void PlayTap()
        {
            if (Time.unscaledTime - _lastTapTime < 0.045f) return;
            _lastTapTime = Time.unscaledTime;
            PlayCue(_uiSource, CueTap, _uiWoodTap, 0.90f, Random.Range(0.95f, 1.07f));
        }

        public void PlaySlidePowder()
        {
            if (Time.unscaledTime - _lastPowderTime < 0.070f) return;
            _lastPowderTime = Time.unscaledTime;
            PlayCue(_foleySource, CuePowderSlide, _powderSlide, 0.54f, Random.Range(0.92f, 1.12f));
        }

        public void PlayAimTension(float power01)
        {
            if (Time.unscaledTime - _lastAimTickTime < 0.085f) return;
            _lastAimTickTime = Time.unscaledTime;
            PlayCue(_foleySource, CueAimTick, _aimTick, Mathf.Lerp(0.32f, 0.62f, power01), Mathf.Lerp(0.86f, 1.26f, power01));
        }

        public void PlayStrikerFlick(float power01)
        {
            PlayCue(_foleySource, CueStrikerFlick, _strikerFlick, Mathf.Lerp(0.62f, 0.98f, power01), Mathf.Lerp(0.90f, 1.14f, power01));
            if (power01 > 0.55f) TriggerHaptic(1);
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

        public void TriggerHaptic(int strength)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator != null)
                    {
                        long ms = strength >= 2 ? 24L : 11L;
                        vibrator.Call("vibrate", ms);
                    }
                }
            }
            catch { }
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
