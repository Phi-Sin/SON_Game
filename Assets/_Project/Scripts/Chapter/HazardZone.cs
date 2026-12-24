using SON.Combat;
using SON.Core;
using SON.Player;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Gai, dịch độc: SON chạm vào thì mất máu và được đưa về chỗ đứng vững gần nhất. Quái đi bộ rơi vào thì tan.
    /// </summary>
    public class HazardZone : MonoBehaviour
    {
        [SerializeField] Rect area;
        [SerializeField] bool toxic;
        float _next;
        PlayerFallRespawn _safe;

        public Rect Bounds => area;
        public void Configure(Rect r, bool isToxic) { area = r; toxic = isToxic; }

        void OnEnable() => Enemies.EnemyHazards.Add(area);
        void OnDisable() => Enemies.EnemyHazards.Remove(area);

        void Update()
        {
            PlayerHealth p = PlayerHealth.Current;
            if (p != null && !p.IsDead)
            {
                Rect h = p.Hurtbox;
                h.xMin += 0.3f; h.xMax -= 0.3f; h.yMax -= 0.4f;
                if (h.Overlaps(area)) Bite(p);
            }
            if (Time.time < _next) return;
            _next = Time.time + 0.2f;
            var all = CombatTarget.Active;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                CombatTarget t = all[i];
                if (!t.IsAlive || t.Invulnerable || !area.Overlaps(t.Bounds) || t.transform.position.y > area.yMax - 0.15f) continue;
                var e = t.GetComponent<Enemies.EnemyController>();
                if (e != null && e.Definition != null && !e.Definition.flying) t.TakeTrueDamage(9999f, FeedKind.Damage);
            }
        }

        void Bite(PlayerHealth p)
        {
            if (_safe == null) _safe = p.GetComponent<PlayerFallRespawn>();
            VfxPool.Play(SpriteBankSO.Fx(toxic ? "status_root" : "hit_kim"), p.Center);
            HitstopService.Heavy();
            AudioDirector.Play(toxic ? "hazard_toxic" : "hazard_spikes");
            p.FallOut(_safe != null ? _safe.SafePosition : (Vector2)p.transform.position + Vector2.up * 4f);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = toxic ? Color.green : Color.red;
            Gizmos.DrawWireCube(area.center, area.size);
        }
    }
}
