using System;
using System.Collections.Generic;
using SON.Core;
using SON.VFX;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Combat
{
    /// <summary>
    /// Đạn bay thẳng (P2-09, có pool): giọt áp lực của Thủy, Cầu Dung Nham của Hỏa. Trúng mục tiêu đầu tiên trên đường
    /// (hoặc tường, hoặc hết tầm) thì nổ: gọi <see cref="Hit"/> cho mỗi mục tiêu trong bán kính nổ.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        ProjectileSpec _spec;
        Vector2 _dir;
        float _travelled;
        VfxHandle _flight;
        Action<Projectile, CombatTarget> _onHit;
        int _worldMask;
        readonly CombatTarget[] _blast = new CombatTarget[16];

        public ElementType Element { get; private set; }
        public float Damage { get; private set; }
        public float ArmorScale { get; private set; }
        public bool Active { get; private set; }
        /// <summary>Đạn của kỹ năng (không tích Spirit khi trúng).</summary>
        public bool FromSkill { get; private set; }

        internal void Launch(in ProjectileSpec spec, Vector2 origin, int facing, ElementType element, float damage, float armorScale,
            bool fromSkill, int worldMask, Action<Projectile, CombatTarget> onHit)
        {
            _spec = spec;
            FromSkill = fromSkill;
            _dir = new Vector2(facing, 0f);
            _travelled = 0f;
            _worldMask = worldMask;
            _onHit = onHit;
            Element = element;
            Damage = damage;
            ArmorScale = armorScale;
            Active = true;
            transform.position = origin;
            gameObject.SetActive(true);
            _flight = VfxPool.Play(spec.flight, origin, facing < 0, 0f, transform);
        }

        void Update()
        {
            if (!Active) return;
            float step = _spec.speed * Time.deltaTime;
            Vector2 pos = transform.position;

            if (_worldMask != 0 && Physics.Raycast(pos, _dir, out RaycastHit wall, step + _spec.radius, _worldMask, QueryTriggerInteraction.Ignore))
            {
                SON.Traversal.ElementGate.StrikeCollider(wall.collider, Element); // P3-01: đạn đúng hệ cũng mở cổng
                Explode(wall.point - (Vector3)(_dir * _spec.radius), null);
                return;
            }

            Vector2 next = pos + _dir * step;
            var swept = new Rect(Mathf.Min(pos.x, next.x) - _spec.radius, pos.y - _spec.radius, Mathf.Abs(step) + _spec.radius * 2f, _spec.radius * 2f);
            int n = CombatTarget.Overlap(swept, _blast);
            if (n > 0)
            {
                // mục tiêu gần nhất theo hướng bay
                CombatTarget first = _blast[0];
                for (int i = 1; i < n; i++)
                    if ((_blast[i].Center.x - pos.x) * _dir.x < (first.Center.x - pos.x) * _dir.x) first = _blast[i];
                Explode(new Vector2(first.Center.x - _dir.x * first.Size.x * 0.5f, pos.y), first);
                return;
            }

            transform.position = next;
            _travelled += step;
            if (_travelled >= _spec.range) Explode(next, null);
        }

        void Explode(Vector2 at, CombatTarget direct)
        {
            Active = false;
            _flight.Stop(true);
            VfxPool.Play(_spec.impact, at, _dir.x < 0f);
            if (_spec.blastRadius > 0f)
            {
                var area = new Rect(at.x - _spec.blastRadius, at.y - _spec.blastRadius, _spec.blastRadius * 2f, _spec.blastRadius * 2f);
                int n = CombatTarget.Overlap(area, _blast);
                for (int i = 0; i < n; i++) _onHit?.Invoke(this, _blast[i]);
            }
            else if (direct != null)
            {
                _onHit?.Invoke(this, direct);
            }
            _onHit = null;
            gameObject.SetActive(false);
            ProjectilePool.Return(this);
        }
    }

    /// <summary>Pool đạn: tạo sẵn, dùng lại, không cấp phát khi chạy.</summary>
    [NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public static class ProjectilePool
    {
        public const int Prewarm = 12;
        static readonly Stack<Projectile> s_free = new Stack<Projectile>(Prewarm);
        static Transform s_root;
        static int s_created;

        public static int Created => s_created;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_free.Clear();
            s_root = null;
            s_created = 0;
        }

        public static Projectile Fire(in ProjectileSpec spec, Vector2 origin, int facing, ElementType element, float damage, float armorScale,
            bool fromSkill, int worldMask, Action<Projectile, CombatTarget> onHit)
        {
            if (s_root == null)
            {
                var go = new GameObject("[ProjectilePool]");
                UnityEngine.Object.DontDestroyOnLoad(go);
                s_root = go.transform;
                for (int i = 0; i < Prewarm; i++) s_free.Push(Create());
            }
            Projectile p = s_free.Count > 0 ? s_free.Pop() : Create();
            p.Launch(spec, origin, facing, element, damage, armorScale, fromSkill, worldMask, onHit);
            return p;
        }

        static Projectile Create()
        {
            var go = new GameObject("Projectile");
            go.SetActive(false);
            go.transform.SetParent(s_root, false);
            s_created++;
            return go.AddComponent<Projectile>();
        }

        internal static void Return(Projectile p)
        {
            if (s_root != null) s_free.Push(p);
        }
    }
}
