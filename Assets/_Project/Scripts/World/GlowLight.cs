using UnityEngine;

namespace SON.World
{
    /// <summary>
    /// Quầng sáng của manifest (<c>lights[]</c>): nhấp nháy kiểu <c>pulse</c> (thở chậm) hoặc <c>flicker</c> (lửa chập chờn),
    /// điều khiển cả Point Light 3D lẫn quad quầng sáng cộng màu. Không cấp phát bộ nhớ khi chạy.
    /// </summary>
    public class GlowLight : MonoBehaviour
    {
        public enum Mode { Steady, Pulse, Flicker }

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly float[] FlickerSteps = { 1f, 0.78f, 0.92f, 0.7f, 0.95f, 0.85f };

        public Mode mode = Mode.Pulse;
        public Color color = Color.white;
        [Range(0f, 1f)] public float alpha = 0.5f;
        [Tooltip("Chu kỳ (s): pulse 6 s, flicker 2.6 s như bản web.")]
        [Min(0.1f)] public float period = 6f;
        public float timeOffset;
        public Light pointLight;
        public Renderer glow;
        [Min(0f)] public float lightIntensity = 1f;

        MaterialPropertyBlock _block;
        Vector3 _glowScale;

        void OnEnable()
        {
            _block ??= new MaterialPropertyBlock();
            if (glow != null) _glowScale = glow.transform.localScale;
            Tick(Time.unscaledTime);
        }

        void OnDisable()
        {
            if (glow != null) glow.transform.localScale = _glowScale;
        }

        void Update() => Tick(Time.unscaledTime);

        /// <summary>Hệ số độ sáng (0..1) tại thời điểm t.</summary>
        public float Level(float t)
        {
            float u = Mathf.Repeat((t + timeOffset) / period, 1f);
            switch (mode)
            {
                case Mode.Pulse: return Mathf.Lerp(1f, 0.62f, 0.5f - 0.5f * Mathf.Cos(u * Mathf.PI * 2f));
                case Mode.Flicker: return FlickerSteps[Mathf.Min(FlickerSteps.Length - 1, (int)(u * FlickerSteps.Length))];
                default: return 1f;
            }
        }

        void Tick(float t)
        {
            float level = Level(t);
            if (pointLight != null) pointLight.intensity = lightIntensity * level;
            if (glow == null) return;
            Color c = color;
            c.a = alpha * level;
            glow.GetPropertyBlock(_block);
            _block.SetColor(BaseColor, c);
            glow.SetPropertyBlock(_block);
            if (mode == Mode.Pulse) glow.transform.localScale = _glowScale * Mathf.Lerp(1f, 1.08f, (1f - level) / 0.38f);
        }

        public static Mode ParseMode(string anim) => anim switch
        {
            "pulse" => Mode.Pulse,
            "flicker" => Mode.Flicker,
            _ => Mode.Steady,
        };
    }
}
