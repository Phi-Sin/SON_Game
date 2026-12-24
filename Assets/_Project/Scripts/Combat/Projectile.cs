using System;
using System.Collections.Generic;
using SON.Core;
using SON.VFX;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Combat
{
    /// <summary>
    /// Đạn bay thẳng (P2-09, có pool): giọt áp lực, cầu lửa, tên, đạn súng, dao phóng. Trúng mục tiêu đầu tiên trên đường
    /// (hoặc tường, hoặc hết tầm) thì nổ: gọi callback cho mỗi mục tiêu trong bán kính nổ. Đạn xuyên đi tiếp, mỗi mục tiêu trúng một lần.
    /// Đạn cũng đánh vỡ thùng, đá, và trúng thú như đòn cận chiến.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        const int MaxPierced = 12;
        ProjectileSpec _spec;
        Vector2 _dir;
        float _travelled;
        VfxHandle _flight;
        Action<Projectile, CombatTarget> _onHit;
        int _worldMask;
        readonly CombatTarget[] _blast = new CombatTarget[16];
        readonly CombatTarget[] _pierced = new CombatTarget[MaxPierced];
        int _piercedCount;
        SpriteRenderer _body, _glow;
        const float LiftFade = 3.5f;

        public ElementType Element { get; private set; }
        public float Damage { get; private set; }
        public float ArmorScale { get; private set; }
        public bool Active { get; private set; }
        /// <summary>Đạn của kỹ năng (không tích Spirit khi trúng).</summary>
        public bool FromSkill { get; private set; }
        public float Stun => _spec.stun;
        public float Root => _spec.root;

        internal void Build()
        {
            _body = Child("Body", SON.Chapter.SortOrder.Player + 1);
            _glow = Child("Glow", SON.Chapter.SortOrder.Player + 2);
        }

        SpriteRenderer Child(string n, int order)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sortingOrder = order;
            r.enabled = false;
            return r;
        }

        internal void Launch(in ProjectileSpec spec, Vector2 origin, Vector2 direction, ElementType element, float damage, float armorScale,
            bool fromSkill, int worldMask, Action<Projectile, CombatTarget> onHit)
        {
            _spec = spec;
            FromSkill = fromSkill;
            _dir = direction;
            _travelled = _back = 0f;
            _piercedCount = 0;
            _worldMask = worldMask;
            _onHit = onHit;
            Element = element;
            Damage = damage;
            ArmorScale = armorScale;
            Active = true;
            transform.SetPositionAndRotation(origin, Quaternion.identity);
            gameObject.SetActive(true);
            _flight = VfxPool.Play(spec.flight, origin, direction.x < 0f, 0f, transform);
            bool drawn = spec.sprite != null && spec.sprite.frames.Length > 0;
            _body.enabled = _glow.enabled = drawn;
            if (!drawn) return;
            _body.sprite = spec.sprite.frames[0];
            _glow.sprite = spec.sprite.frames[spec.sprite.frames.Length - 1];
            if (ProjectilePool.BodyMaterial != null) { _body.sharedMaterial = ProjectilePool.BodyMaterial; _glow.sharedMaterial = ProjectilePool.GlowMaterial; }
            _glow.color = Elements.Color(element);
            Lift();
            _body.transform.localRotation = _glow.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        float _back;
        /// <summary>Khoảng từ người bắn tới đầu nòng (u): khung đầu tiên quét cả đoạn này, để quái hay cửa đứng sát người không bị bắn lọt qua.</summary>
        public void SweepFromBody(float distance) => _back = distance;

        void Update()
        {
            if (!Active) return;
            float step = _spec.speed * Time.deltaTime;
            Vector2 pos = transform.position;
            float back = _back;
            _back = 0f;
            if (_spec.spin != 0f) { var q = Quaternion.Euler(0f, 0f, _spec.spin * Time.deltaTime * -Mathf.Sign(_dir.x)); _body.transform.localRotation *= q; _glow.transform.localRotation *= q; }

            if (_worldMask != 0 && Physics.Raycast(pos - _dir * back, _dir, out RaycastHit wall, back + step + _spec.radius, _worldMask, QueryTriggerInteraction.Ignore))
            {
                SON.Traversal.ElementGate.StrikeCollider(wall.collider, Element); // P3-01: đạn đúng hệ cũng mở cổng
                Vector2 at = (Vector2)wall.point - _dir * _spec.radius;
                SON.World.StrikeReceivers.Strike(new Rect(at.x - 0.6f, at.y - 0.6f, 1.2f, 1.2f), Element);
                Explode(at, null);
                return;
            }

            Vector2 next = pos + _dir * step;
            Vector2 from = pos - _dir * back;
            Vector2 lo = Vector2.Min(from, next) - Vector2.one * _spec.radius, hi = Vector2.Max(from, next) + Vector2.one * _spec.radius;
            var swept = new Rect(lo, hi - lo);
            int n = CombatTarget.Overlap(swept, _blast);
            if (n > 0 && _spec.pierce)
            {
                for (int i = 0; i < n; i++) Pierce(_blast[i]);
            }
            else if (n > 0)
            {
                // mục tiêu gần nhất theo hướng bay
                CombatTarget first = _blast[0];
                for (int i = 1; i < n; i++)
                    if (Vector2.Dot(_blast[i].Center - pos, _dir) < Vector2.Dot(first.Center - pos, _dir)) first = _blast[i];
                Explode(Mathf.Abs(_dir.x) > 0.5f ? new Vector2(first.Center.x - Mathf.Sign(_dir.x) * first.Size.x * 0.5f, pos.y) : next, first);
                return;
            }
            if (SON.World.StrikeReceivers.Strike(swept, Element) > 0 && !_spec.pierce) { Explode(next, null); return; }

            transform.position = next;
            _travelled += step;
            if (_spec.visualLift > 0f) Lift();
            if (_travelled >= _spec.range) Explode(next, null);
        }

        void Lift()
        {
            float k = 1f - Mathf.Clamp01(_travelled / LiftFade);
            _body.transform.localPosition = _glow.transform.localPosition = new Vector3(0f, _spec.visualLift * k * k, 0f);
        }

        void Pierce(CombatTarget t)
        {
            for (int i = 0; i < _piercedCount; i++) if (_pierced[i] == t) return;
            if (_piercedCount >= MaxPierced) return;
            _pierced[_piercedCount++] = t;
            _onHit?.Invoke(this, t);
        }

        void Explode(Vector2 at, CombatTarget direct)
        {
            Active = false;
            _flight.Stop(true);
            // trúng quái thì đã có tia trúng đòn của hệ; hiệu ứng riêng chỉ cho tường và đạn nổ
            if (direct == null || _spec.blastRadius > 0f) VfxPool.Play(_spec.impact, at, _dir.x < 0f);
            if (_spec.blastRadius > 0f)
            {
                var area = new Rect(at.x - _spec.blastRadius, at.y - _spec.blastRadius, _spec.blastRadius * 2f, _spec.blastRadius * 2f);
                SON.World.StrikeReceivers.Strike(area, Element);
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
        public const int Prewarm = 24;
        static readonly Stack<Projectile> s_free = new Stack<Projectile>(Prewarm);
        static Transform s_root;
        static int s_created;

        public static int Created => s_created;
        public static Material BodyMaterial { get; private set; }
        public static Material GlowMaterial { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_free.Clear();
            s_root = null;
            s_created = 0;
            BodyMaterial = GlowMaterial = null;
        }

        /// <summary>Vật liệu cho đạn có hình riêng (tên, đạn, dao).</summary>
        public static void Configure(Material body, Material glow) { BodyMaterial = body; GlowMaterial = glow; }

        public static Projectile Fire(in ProjectileSpec spec, Vector2 origin, int facing, ElementType element, float damage, float armorScale,
            bool fromSkill, int worldMask, Action<Projectile, CombatTarget> onHit) =>
            Fire(spec, origin, new Vector2(facing, 0f), element, damage, armorScale, fromSkill, worldMask, onHit);

        public static Projectile Fire(in ProjectileSpec spec, Vector2 origin, Vector2 direction, ElementType element, float damage, float armorScale,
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
            p.Launch(spec, origin, direction, element, damage, armorScale, fromSkill, worldMask, onHit);
            return p;
        }

        static Projectile Create()
        {
            var go = new GameObject("Projectile");
            go.SetActive(false);
            go.transform.SetParent(s_root, false);
            s_created++;
            var p = go.AddComponent<Projectile>();
            p.Build();
            return p;
        }

        internal static void Return(Projectile p)
        {
            if (s_root != null) s_free.Push(p);
        }
    }
}
