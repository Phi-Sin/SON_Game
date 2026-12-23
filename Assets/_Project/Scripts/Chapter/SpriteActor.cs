using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Phát một clip khung hình trên SpriteRenderer. Không cấp phát khi chạy.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteActor : MonoBehaviour
    {
        [SerializeField] VfxClipSO clip;
        [Tooltip("Lệch pha lúc bắt đầu (giây) để các vật giống nhau không chuyển động đều nhau.")]
        [SerializeField] float phase;
        [SerializeField] bool unscaled;

        SpriteRenderer _r;
        float _time;

        public SpriteRenderer Renderer => _r != null ? _r : _r = GetComponent<SpriteRenderer>();
        public VfxClipSO Clip => clip;
        public float Speed { get; set; } = 1f;
        public float ClipTime => _time;
        /// <summary>Clip không lặp đã chạy hết.</summary>
        public bool Done => clip == null || (!clip.loop && _time >= clip.Duration);
        public bool Unscaled { get => unscaled; set => unscaled = value; }

        public void Configure(VfxClipSO c, float phaseSeconds = 0f)
        {
            clip = c;
            phase = phaseSeconds;
            if (c != null && c.frames.Length > 0) Renderer.sprite = c.frames[0];
        }

        void OnEnable()
        {
            _time = phase;
            Show();
        }

        /// <summary>Đổi clip; cùng clip thì chạy tiếp trừ khi <paramref name="restart"/>.</summary>
        public void Play(VfxClipSO c, bool restart = false)
        {
            if (c == null || (c == clip && !restart)) return;
            clip = c;
            _time = 0f;
            Show();
        }

        /// <summary>Đặt thẳng tiến độ 0..1 của clip (báo trước đòn dài bao lâu thì hoạt ảnh dài bấy lâu).</summary>
        public void Scrub(VfxClipSO c, float progress)
        {
            if (c == null) return;
            clip = c;
            _time = Mathf.Clamp01(progress) * c.Duration * 0.999f;
            Show();
        }

        public void Tick(float dt)
        {
            _time += dt * Speed;
            Show();
        }

        void Update() => Tick(unscaled ? Time.unscaledDeltaTime : Time.deltaTime);

        void Show()
        {
            if (clip == null || clip.frames == null || clip.frames.Length == 0) return;
            int n = clip.frames.Length, f = (int)(_time * clip.fps);
            f = clip.loop ? ((f % n) + n) % n : Mathf.Clamp(f, 0, n - 1);
            Sprite s = clip.frames[f];
            if (Renderer.sprite != s) _r.sprite = s;
        }
    }
}
