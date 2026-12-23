using SON.Combat;
using SON.Core;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Máy dập: treo cao, rung báo trước, nện nhanh xuống sàn rồi kéo lên chậm.</summary>
    public class PressHammer : MonoBehaviour
    {
        public const float Lift = 8.5f;
        [SerializeField, Min(1f)] float period = 2.4f;
        [SerializeField] float phase;
        [SerializeField] Transform head;
        float _floor;
        bool _down;

        public void Configure(Transform h, float p, float ph) { head = h; period = p; phase = ph; }
        void Awake() => _floor = transform.position.y;

        /// <summary>Độ cao mặt búa so với sàn; <paramref name="deadly"/> khi đang nện xuống.</summary>
        public static float Height(float t, float period, out bool deadly, out bool shake)
        {
            float k = Mathf.Repeat(t, period) / period;
            shake = k > 0.42f && k < 0.58f;
            deadly = false;
            if (k < 0.58f) return Lift;
            if (k < 0.64f) { deadly = true; float q = (k - 0.58f) / 0.06f; return Lift * (1f - q * q); }
            if (k < 0.74f) { deadly = k < 0.68f; return 0f; }
            return Lift * Mathf.SmoothStep(0f, 1f, (k - 0.74f) / 0.26f);
        }

        void Update()
        {
            float y = Height(Time.time + phase, period, out bool deadly, out bool shake);
            Vector3 p = head.localPosition;
            p.x = shake ? Mathf.Sin(Time.time * 70f) * 0.09f : 0f;
            p.y = y;
            head.localPosition = p;
            bool down = y <= 0.01f;
            if (down && !_down)
            {
                VfxPool.Play(SpriteBankSO.Fx("slam_impact"), transform.position);
                AudioDirector.PlayAt("hazard_press", transform.position);
            }
            _down = down;
            if (!deadly) return;
            PlayerHealth s = PlayerHealth.Current;
            if (s == null || s.Invulnerable) return;
            var zone = new Rect(transform.position.x - 1.9f, _floor + y, 3.8f, 6f);
            if (zone.Overlaps(s.Hurtbox)) s.TakeHit(ChapterContentSO.Current != null ? ChapterContentSO.Current.pressDamage : 25f, ElementType.Kim, transform.position, 1.4f);
        }
    }
}
