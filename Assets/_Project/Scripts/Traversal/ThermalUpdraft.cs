using SON.Player;
using UnityEngine;

namespace SON.Traversal
{
    /// <summary>
    /// Luồng khí nóng bốc thẳng lên (P3-05, Vùng Hỏa): SON đang Lướt Khí Nóng trong vùng này thì bay vút lên.
    /// Không lướt thì đi xuyên qua như không khí thường. Lực yếu dần ở phần trên cùng (<see cref="fadeTop"/>).
    /// </summary>
    public class ThermalUpdraft : EnvironmentVolume
    {
        [Tooltip("Gia tốc đẩy lên (u/s²) khi đang lướt.")]
        [SerializeField, Min(0f)] float strength = 40f;
        [Tooltip("Phần trên cùng của cột (tỉ lệ chiều cao) mà lực giảm dần về 0.")]
        [SerializeField, Range(0f, 1f)] float fadeTop = 0.25f;

        public float Strength => strength;

        public void Configure(Rect column, float accel)
        {
            area = column;
            strength = accel;
        }

        protected override void Contribute(Vector2 center, ref EnvironmentSample s)
        {
            float t = (center.y - area.yMin) / Mathf.Max(0.01f, area.height);
            float k = fadeTop > 0f ? Mathf.Clamp01((1f - t) / fadeTop) : 1f;
            s.Updraft += strength * k;
        }

        protected override Color GizmoColor => new Color(1f, 0.55f, 0.2f, 0.9f);
    }
}
