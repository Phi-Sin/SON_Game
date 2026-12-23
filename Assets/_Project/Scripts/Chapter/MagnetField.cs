using SON.Player;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Xung từ trường: theo nhịp, đẩy SON sang một phía. Lướt thì thắng được lực đẩy.</summary>
    public class MagnetField : EnvironmentVolume
    {
        public const float Period = 3f, On = 1.7f;
        [SerializeField] int direction = 1;
        [SerializeField] float force = 4.6f;
        [SerializeField] SpriteRenderer[] arcs;
        bool _on;

        public void Configure(Rect r, int dir, SpriteRenderer[] a) { area = r; direction = dir; arcs = a; }
        public static bool Active_(float t) => Mathf.Repeat(t, Period) < On;

        protected override void Contribute(Vector2 center, ref EnvironmentSample s)
        {
            if (Active_(Time.time)) s.Push.x += direction * force;
        }

        void Update()
        {
            bool on = Active_(Time.time);
            if (on && !_on) AudioDirector.PlayAt("hazard_magnet", area.center, 0.6f);
            _on = on;
            if (arcs == null) return;
            for (int i = 0; i < arcs.Length; i++)
            {
                SpriteRenderer r = arcs[i];
                float k = Mathf.Repeat(Time.time * 0.9f + i / (float)arcs.Length, 1f);
                float x = direction > 0 ? Mathf.Lerp(area.xMin, area.xMax, k) : Mathf.Lerp(area.xMax, area.xMin, k);
                r.transform.position = new Vector3(x, area.yMin + 0.8f + (i * 1.37f) % (area.height - 1.2f), -0.3f);
                Color c = r.color;
                c.a = on ? Mathf.Sin(k * Mathf.PI) * 0.55f : 0f;
                r.color = c;
            }
        }

        protected override Color GizmoColor => new Color(0.5f, 0.5f, 1f);
    }
}
