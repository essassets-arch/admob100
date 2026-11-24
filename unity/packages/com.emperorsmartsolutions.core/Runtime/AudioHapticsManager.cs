using UnityEngine;

namespace Emperor.Core
{
    /// <summary>
    /// Zero-latency pooled AudioSource + pitch-escalating combo feedback & mobile haptics.
    /// </summary>
    public class AudioHapticsManager : MonoBehaviour
    {
        [SerializeField] private int poolSize = 8;
        public bool SoundEnabled { get; set; } = true;
        public bool HapticsEnabled { get; set; } = true;

        private AudioSource[] _pool;
        private int _cursor;

        private void Awake()
        {
            _pool = new AudioSource[Mathf.Max(2, poolSize)];
            for (int i = 0; i < _pool.Length; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                _pool[i] = src;
            }
        }

        public void PlayClip(AudioClip clip, float volume = 0.85f, int comboStep = 0)
        {
            if (!SoundEnabled || clip == null || _pool == null) return;
            var src = _pool[_cursor];
            _cursor = (_cursor + 1) % _pool.Length;
            // Subtle pentatonic pitch rise on consecutive line clears / combos
            src.pitch = Mathf.Clamp(1.0f + comboStep * 0.06f, 0.85f, 1.6f);
            src.PlayOneShot(clip, volume);
        }

        public void TriggerLightHaptic()
        {
            if (!HapticsEnabled) return;
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }
    }
}
