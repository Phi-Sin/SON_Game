using UnityEngine;

namespace SON.World
{
    /// <summary>
    /// Âm thanh nền của một vùng (spec §8.5): một vòng lặp liền mạch phát 2D, mờ dần vào khi bật và mờ ra khi tắt.
    /// Gắn lên gốc bộ nền thế giới; <see cref="WorldShowcase"/> đổi vùng thì đổi luôn âm nền.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class WorldAmbience : MonoBehaviour
    {
        [SerializeField] AudioClip clip;
        [SerializeField, Range(0f, 1f)] float volume = 0.6f;
        [Tooltip("Số giây mờ vào / mờ ra.")]
        [SerializeField, Min(0f)] float fade = 1.5f;

        AudioSource _source;
        float _target;

        public AudioClip Clip { get => clip; set => clip = value; }
        public float Volume { get => volume; set => volume = value; }

        void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = true;
            _source.spatialBlend = 0f;
        }

        void OnEnable()
        {
            if (clip == null) return;
            _source.clip = clip;
            _source.volume = 0f;
            _target = volume;
            _source.Play();
        }

        void OnDisable()
        {
            if (_source != null) _source.Stop();
        }

        /// <summary>Mờ dần về 0 (rồi để người gọi huỷ đối tượng).</summary>
        public void FadeOut() => _target = 0f;

        void Update()
        {
            if (_source == null || !_source.isPlaying) return;
            float step = fade > 0f ? Time.unscaledDeltaTime / fade : 1f;
            _source.volume = Mathf.MoveTowards(_source.volume, _target, step * Mathf.Max(volume, 0.01f));
        }
    }
}
