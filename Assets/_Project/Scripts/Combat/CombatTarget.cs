using System;
using System.Collections.Generic;
using SON.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Combat
{
    /// <summary>
    /// Thứ đánh được có Giáp Nguyên Tố (P2-03): hình nộm trong phòng thử, sau này là quái Bacterian.
    /// Vùng trúng đòn là hình chữ nhật trên mặt chơi Z = 0, gốc ở chân. Nhận các trạng thái của phản ứng Tương Sinh
    /// (thiêu đốt, làm chậm, trói chân). Hình nộm tự hồi sinh sau khi bị hạ.
    /// </summary>
    [NoAutoStaticsCleanup] // danh sách tự dọn qua OnEnable/OnDisable
    public class CombatTarget : MonoBehaviour
    {
        static readonly List<CombatTarget> s_active = new List<CombatTarget>(32);

        [SerializeField] CombatTuningSO tuning;
        [SerializeField] ElementType element = ElementType.Kim;
        [SerializeField, Min(0f)] float maxArmor = 60f;
        [SerializeField, Min(1f)] float maxHp = 150f;
        [Tooltip("Vùng trúng đòn (rộng × cao, u), gốc ở chân.")]
        [SerializeField] Vector2 size = new Vector2(1.6f, 3.2f);
        [Tooltip("Quái thường: bị Tưới Mầm Hồi Sinh trói chân. Tinh anh / Boss bỏ chọn.")]
        [SerializeField] bool rootable = true;
        [Tooltip("Hình nộm phòng thử: tự hồi đầy sau khi bị hạ.")]
        [SerializeField] bool trainingDummy = true;
        [SerializeField, Min(0f)] float respawnDelay = 2f;

        const float BurnTick = 0.5f;
        float _burnDps, _burnAccum, _burnTickTimer;
        float _deadTimer;

        public static IReadOnlyList<CombatTarget> Active => s_active;

        public ElementalArmor Armor { get; private set; }
        public ElementType Element => element;
        public Vector2 Size => size;
        public bool Rootable => rootable;
        public float BurnRemaining { get; private set; }
        public float SlowRemaining { get; private set; }
        public float SlowAmount { get; private set; }
        public float RootRemaining { get; private set; }
        public float HitFlash { get; private set; }

        /// <summary>Mỗi đòn trúng (kể cả hấp thụ / dội bật).</summary>
        public event Action<CombatTarget, HitReport> Hit;
        public event Action<CombatTarget> Revived;

        public Vector2 Center => (Vector2)transform.position + Vector2.up * (size.y * 0.5f);
        public Rect Bounds => new Rect((Vector2)transform.position - new Vector2(size.x * 0.5f, 0f), size);
        public bool IsAlive => Armor != null && !Armor.IsDead;

        /// <summary>Cấu hình bằng code (công cụ dựng scene, test).</summary>
        public void Configure(CombatTuningSO combatTuning, ElementType e, float armor, float hp)
        {
            tuning = combatTuning;
            element = e;
            maxArmor = armor;
            maxHp = hp;
            Armor = tuning != null ? new ElementalArmor(element, maxArmor, maxHp, tuning) : null;
        }

        void Awake()
        {
            if (Armor == null && tuning != null) Armor = new ElementalArmor(element, maxArmor, maxHp, tuning);
        }

        void OnEnable() => s_active.Add(this);
        void OnDisable() => s_active.Remove(this);

        public HitReport TakeHit(ElementType attacker, float damage, bool critical)
        {
            if (!IsAlive) return default;
            HitReport r = Armor.ApplyHit(attacker, damage);
            r.Critical = critical;
            HitFlash = 0.1f;
            Push(r);
            Hit?.Invoke(this, r);
            if (r.Shattered) ShatterWave();
            return r;
        }

        /// <summary>Sát thương thẳng vào máu (sóng nổ, thiêu đốt).</summary>
        public void TakeTrueDamage(float amount, FeedKind kind)
        {
            if (!IsAlive || amount <= 0f) return;
            Armor.ApplyTrueDamage(amount);
            CombatFeed.Push(new FeedEntry
            {
                Position = Center, Kind = kind, Value = amount, Element = element, Time = Time.time,
            });
        }

        void ShatterWave()
        {
            HitstopService.Heavy();
            float r2 = tuning.shatterRadius * tuning.shatterRadius;
            Vector2 c = Center;
            for (int i = s_active.Count - 1; i >= 0; i--)
            {
                CombatTarget t = s_active[i];
                if (!t.IsAlive || (t.Center - c).sqrMagnitude > r2) continue;
                t.TakeTrueDamage(t.Armor.MaxHp * tuning.shatterAoePercent, FeedKind.Damage);
            }
        }

        public void ApplyBurn(float dps, float duration)
        {
            if (!IsAlive) return;
            _burnDps = Mathf.Max(_burnDps, dps);
            BurnRemaining = Mathf.Max(BurnRemaining, duration);
        }

        public void ApplySlow(float amount, float duration)
        {
            if (!IsAlive) return;
            SlowAmount = Mathf.Max(SlowAmount, amount);
            SlowRemaining = Mathf.Max(SlowRemaining, duration);
        }

        public void ApplyRoot(float duration)
        {
            if (!IsAlive || !rootable) return;
            RootRemaining = Mathf.Max(RootRemaining, duration);
        }

        void Update()
        {
            if (Armor == null) return;
            float dt = Time.deltaTime;
            HitFlash = Mathf.Max(0f, HitFlash - dt);

            if (!IsAlive)
            {
                if (!trainingDummy) return;
                _deadTimer += dt;
                if (_deadTimer >= respawnDelay) Revive();
                return;
            }

            Armor.Tick(dt);
            if (RootRemaining > 0f) RootRemaining -= dt;
            if (SlowRemaining > 0f && (SlowRemaining -= dt) <= 0f) SlowAmount = 0f;
            if (BurnRemaining > 0f)
            {
                BurnRemaining -= dt;
                _burnAccum += _burnDps * dt;
                _burnTickTimer += dt;
                if (_burnTickTimer >= BurnTick || BurnRemaining <= 0f)
                {
                    _burnTickTimer = 0f;
                    float a = _burnAccum;
                    _burnAccum = 0f;
                    TakeTrueDamage(a, FeedKind.Burn);
                }
                if (BurnRemaining <= 0f) _burnDps = 0f;
            }
        }

        public void Revive()
        {
            _deadTimer = 0f;
            BurnRemaining = SlowRemaining = RootRemaining = 0f;
            _burnDps = _burnAccum = 0f;
            Armor.ResetFull();
            Revived?.Invoke(this);
        }

        void Push(in HitReport r)
        {
            FeedKind kind = r.Outcome.Relation switch
            {
                ElementRelation.SameElement when !r.Outcome.BareCore => FeedKind.Absorb,
                ElementRelation.Resisted when !r.Outcome.BareCore => FeedKind.Recoil,
                _ => FeedKind.Damage,
            };
            CombatFeed.Push(new FeedEntry
            {
                Position = Center, Kind = kind,
                Value = kind == FeedKind.Absorb ? r.Outcome.ArmorHeal : r.Outcome.HpDamage + r.Outcome.ArmorDamage,
                Element = r.AttackerElement, Relation = r.Outcome.Relation, Critical = r.Critical,
                BareCore = r.Outcome.BareCore, Time = Time.time,
            });
            if (r.Shattered)
                CombatFeed.Push(new FeedEntry { Position = Center + Vector2.up, Kind = FeedKind.Shatter, Element = r.AttackerElement, Time = Time.time });
        }

        /// <summary>Các mục tiêu còn sống chạm vùng <paramref name="area"/>; không cấp phát.</summary>
        public static int Overlap(Rect area, CombatTarget[] results)
        {
            int n = 0;
            for (int i = 0; i < s_active.Count && n < results.Length; i++)
            {
                CombatTarget t = s_active[i];
                if (t.IsAlive && t.Bounds.Overlaps(area)) results[n++] = t;
            }
            return n;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Elements.Color(element);
            Rect b = Bounds;
            Gizmos.DrawWireCube(new Vector3(b.center.x, b.center.y, transform.position.z), new Vector3(b.width, b.height, 0.2f));
        }
    }
}
