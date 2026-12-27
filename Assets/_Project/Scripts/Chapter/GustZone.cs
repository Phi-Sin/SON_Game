using SON.Combat;
using SON.Player;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Cơn gió theo đợt (bão cát vùng Thổ, mưa giông vùng Thủy, gió tro vùng Hỏa): mỗi chu kỳ có một đoạn lặng để đi,
    /// một đoạn báo trước, rồi gió đẩy SON lùi lại và vệt gió che bớt tầm nhìn. Núp sau vách hay lướt thì qua được.
    /// </summary>
    public class GustZone : EnvironmentVolume
    {
        [SerializeField] float force = -4.4f, period = 9f, blow = 4f;
        [SerializeField] SpriteRenderer[] streaks;
        [SerializeField] SpriteRenderer veil;
        [SerializeField] Color color = Color.white;
        bool _on;
        float _k;

        public void Configure(Rect r, float push, float cycle, float seconds, SpriteRenderer[] s, SpriteRenderer v, Color c)
        { area = r; force = push; period = cycle; blow = seconds; streaks = s; veil = v; color = c; }

        /// <summary>Sức gió 0..1 ở thời điểm t: lặng, dâng trong 0,8 giây, thổi, rồi tắt dần.</summary>
        public static float Power(float t, float period, float blow)
        {
            float k = Mathf.Repeat(t, period) - (period - blow);
            return k < 0f ? 0f : Mathf.Clamp01(k / 0.8f) * Mathf.Clamp01((blow - k) / 0.6f);
        }

        protected override void Contribute(Vector2 center, ref EnvironmentSample s) => s.Push.x += force * Power(Time.time, period, blow);

        void Update()
        {
            PlayerHealth p = PlayerHealth.Current;
            bool inside = p != null && area.Contains(p.Center);
            float power = Power(Time.time, period, blow);
            bool on = power > 0.05f;
            if (on && !_on && inside) AudioDirector.Play("quake", 0.35f);
            _on = on;
            _k = Mathf.MoveTowards(_k, inside ? power : 0f, Time.deltaTime * 1.6f);
            bool show = _k > 0.01f;
            Vector2 c = p != null ? p.Center : area.center;
            veil.enabled = show;
            if (show)
            {
                veil.transform.position = new Vector3(c.x, c.y, -0.5f);
                Color v = color; v.a = 0.34f * _k; veil.color = v;
            }
            for (int i = 0; i < streaks.Length; i++)
            {
                SpriteRenderer r = streaks[i];
                r.enabled = show;
                if (!show) continue;
                float seed = Mathf.Repeat(i * 0.61803f, 1f), k = Mathf.Repeat(Time.time * (0.7f + 0.6f * seed) + seed, 1f);
                float x = Mathf.Lerp(-42f, 42f, force > 0f ? k : 1f - k);
                r.transform.position = new Vector3(c.x + x, c.y - 17f + 38f * Mathf.Repeat(seed * 7.3f, 1f) + Mathf.Sin(Time.time * 2f + i) * 0.7f, -0.6f);
                Color q = color; q.a = Mathf.Sin(k * Mathf.PI) * 0.6f * _k; r.color = q;
            }
        }

        protected override Color GizmoColor => new Color(1f, 0.8f, 0.4f);
    }
}
