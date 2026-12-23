using SON.Combat;
using SON.Core;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Lưỡi cưa chạy qua lại trên một đoạn thẳng.</summary>
    public class SawBlade : MonoBehaviour
    {
        [SerializeField] Vector2 travel;
        [SerializeField, Min(0.2f)] float time = 2.4f;
        [SerializeField] float phase;
        [SerializeField] float radius = 1.8f;
        Vector2 _from;

        public void Configure(Vector2 d, float seconds, float p) { travel = d; time = Mathf.Max(0.2f, seconds); phase = p; }
        void Awake() => _from = transform.position;

        /// <summary>Vị trí ở thời điểm <paramref name="t"/> (dùng cho cả công cụ kiểm tra đường đi).</summary>
        public static Vector2 At(Vector2 from, Vector2 travel, float time, float phase, float t) =>
            from + travel * (0.5f - 0.5f * Mathf.Cos((t + phase) / time * Mathf.PI));

        void Update()
        {
            Vector2 c = At(_from, travel, time, phase, Time.time);
            transform.position = new Vector3(c.x, c.y, transform.position.z);
            PlayerHealth p = PlayerHealth.Current;
            if (p == null || p.Invulnerable) return;
            Rect h = p.Hurtbox;
            Vector2 q = new Vector2(Mathf.Clamp(c.x, h.xMin, h.xMax), Mathf.Clamp(c.y, h.yMin, h.yMax));
            if ((q - c).sqrMagnitude > radius * radius) return;
            if (p.TakeHit(ChapterContentSO.Current != null ? ChapterContentSO.Current.sawDamage : 18f, ElementType.Kim, c, 1.2f)) AudioDirector.Play("hazard_saw");
        }
    }
}
