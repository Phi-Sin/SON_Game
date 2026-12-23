using SON.Combat;
using SON.Core;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Miệng xả hơi nóng: phụt lên theo nhịp, đứng trong luồng thì bỏng.</summary>
    public class SteamVent : MonoBehaviour
    {
        public const float Period = 2.6f;
        [SerializeField] float height = 5f;
        [SerializeField] float phase;
        [SerializeField] SpriteActor jet;
        bool _on;

        public void Configure(SpriteActor j, float h, float p) { jet = j; height = h; phase = p; }

        /// <summary>0 = tắt, 0..1 = cao dần; dưới 0.25 chỉ là khói báo trước.</summary>
        public static float Power(float t)
        {
            float k = Mathf.Repeat(t, Period);
            if (k < 1.1f) return 0f;
            if (k < 1.5f) return 0.18f;
            if (k < 1.65f) return Mathf.Lerp(0.18f, 1f, (k - 1.5f) / 0.15f);
            if (k < 2.4f) return 1f;
            return Mathf.Lerp(1f, 0f, (k - 2.4f) / 0.2f);
        }

        void Update()
        {
            float k = Power(Time.time + phase);
            bool vis = k > 0.01f;
            if (jet.Renderer.enabled != vis) jet.Renderer.enabled = vis;
            if (vis) jet.transform.localScale = new Vector3(0.8f + 0.2f * k, k * height / 5.4f, 1f);
            bool hot = k > 0.6f;
            if (hot && !_on) AudioDirector.PlayAt("hazard_vent", transform.position, 0.7f);
            _on = hot;
            if (!hot) return;
            PlayerHealth p = PlayerHealth.Current;
            if (p == null || p.Invulnerable) return;
            var zone = new Rect(transform.position.x - 0.7f, transform.position.y, 1.4f, height * k);
            if (zone.Overlaps(p.Hurtbox)) p.TakeHit(ChapterContentSO.Current != null ? ChapterContentSO.Current.hazardDamage : 15f, ElementType.Hoa, new Vector2(transform.position.x, transform.position.y), 1f);
        }
    }
}
