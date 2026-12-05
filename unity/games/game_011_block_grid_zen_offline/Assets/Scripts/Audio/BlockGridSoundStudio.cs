using UnityEngine;

namespace Emperor.BlockGridZen
{
    /// <summary>
    /// Modal wood & pentatonic marimba studio audio manager for Block Grid Zen.
    /// Loads warm acoustic WAV stems from Resources/Audio/ (zero raw synthetic oscillator beeps).
    /// </summary>
    public class BlockGridSoundStudio : MonoBehaviour
    {
        private const string PrefSfxKey = "blockgrid_sfx_enabled";
        private const string PrefHapticsKey = "blockgrid_haptics_enabled";

        public static BlockGridSoundStudio Instance { get; private set; }

        public bool SfxEnabled { get; private set; } = true;
        public bool HapticsEnabled { get; private set; } = true;

        private AudioSource _source;
        private AudioClip _uiTap;
        private AudioClip _woodPickup;
        private AudioClip _woodPlace;
        private AudioClip _woodReject;
        private AudioClip _clear1;
        private AudioClip _clear2;
        private AudioClip _clear3;
        private AudioClip _comboChime;
        private AudioClip _coinClink;
        private AudioClip _victoryZen;
        private AudioClip _gameOverSoft;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            SfxEnabled = PlayerPrefs.GetInt(PrefSfxKey, 1) == 1;
            HapticsEnabled = PlayerPrefs.GetInt(PrefHapticsKey, 1) == 1;

            _source = gameObject.GetComponent<AudioSource>();
            if (_source == null) _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;

            _uiTap = Resources.Load<AudioClip>("Audio/sfx_ui_tap");
            _woodPickup = Resources.Load<AudioClip>("Audio/sfx_wood_pickup");
            _woodPlace = Resources.Load<AudioClip>("Audio/sfx_wood_place");
            _woodReject = Resources.Load<AudioClip>("Audio/sfx_wood_reject");
            _clear1 = Resources.Load<AudioClip>("Audio/sfx_clear_1");
            _clear2 = Resources.Load<AudioClip>("Audio/sfx_clear_2");
            _clear3 = Resources.Load<AudioClip>("Audio/sfx_clear_3");
            _comboChime = Resources.Load<AudioClip>("Audio/sfx_combo_chime");
            _coinClink = Resources.Load<AudioClip>("Audio/sfx_coin_clink");
            _victoryZen = Resources.Load<AudioClip>("Audio/sfx_victory_zen");
            _gameOverSoft = Resources.Load<AudioClip>("Audio/sfx_gameover_soft");
        }

        public void SetSfxEnabled(bool enabled)
        {
            SfxEnabled = enabled;
            PlayerPrefs.SetInt(PrefSfxKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            if (enabled) PlayUiTap();
        }

        public void SetHapticsEnabled(bool enabled)
        {
            HapticsEnabled = enabled;
            PlayerPrefs.SetInt(PrefHapticsKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            if (enabled) TriggerHaptic(18);
        }

        public void PlayUiTap() => PlayOneShot(_uiTap, 0.65f, 1.0f);
        public void PlayWoodPickup() => PlayOneShot(_woodPickup, 0.72f, 1.0f);
        public void PlayWoodPlace()
        {
            PlayOneShot(_woodPlace, 0.85f, Random.Range(0.96f, 1.04f));
            TriggerHaptic(14);
        }

        public void PlayWoodReject()
        {
            PlayOneShot(_woodReject, 0.75f, 0.98f);
            TriggerHaptic(22);
        }

        public void PlayClear(int totalClears, int comboStreak)
        {
            AudioClip clip = totalClears >= 3 ? _clear3 : totalClears == 2 ? _clear2 : _clear1;
            float pitch = 1.0f + Mathf.Clamp(comboStreak - 1, 0, 5) * 0.055f;
            PlayOneShot(clip, 0.92f, pitch);
            if (comboStreak >= 2 || totalClears >= 2)
            {
                PlayOneShot(_comboChime, 0.78f, 1.0f);
            }
            TriggerHaptic(28);
        }

        public void PlayCoinClink() => PlayOneShot(_coinClink, 0.82f, 1.0f);
        public void PlayVictory() => PlayOneShot(_victoryZen, 0.95f, 1.0f);
        public void PlayGameOver() => PlayOneShot(_gameOverSoft, 0.85f, 1.0f);

        private void PlayOneShot(AudioClip clip, float volume, float pitch)
        {
            if (!SfxEnabled || clip == null || _source == null) return;
            _source.pitch = pitch;
            _source.PlayOneShot(clip, volume);
        }

        public void TriggerHaptic(long milliseconds)
        {
            if (!HapticsEnabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator != null && vibrator.Call<bool>("hasVibrator"))
                    {
                        using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                        {
                            int sdk = version.GetStatic<int>("SDK_INT");
                            if (sdk >= 26)
                            {
                                using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                                using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, -1))
                                {
                                    vibrator.Call("vibrate", effect);
                                }
                            }
                            else
                            {
                                vibrator.Call("vibrate", milliseconds);
                            }
                        }
                    }
                }
            }
            catch
            {
                // Ignore devices without a vibrator hardware unit.
            }
#endif
        }
    }
}
