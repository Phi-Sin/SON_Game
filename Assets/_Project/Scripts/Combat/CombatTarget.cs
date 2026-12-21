using System;
using System.Collections.Generic;
using SON.Core;
using SON.VFX;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Combat
{
    /// <summary>
    /// Thứ đánh được có Giáp Nguyên Tố (P2-03): hình nộm trong phòng thử, sau này là quái Bacterian.
    /// Vùng trúng đòn là hình chữ nhật trên mặt chơi Z = 0, gốc ở chân. Nhận các trạng thái của phản ứng Tương Sinh
    /// (thiêu đốt, làm chậm, trói chân) và của kỹ năng (choáng, đẩy lùi). Hình nộm tự hồi sinh sau khi bị hạ
    /// và tự trôi về chỗ cũ sau khi bị đẩy.
    /// </summary>
    /// <summary>Khiên của quái Tinh Anh: chặn đòn đến từ phía <c>attackerSide</c> (−1 trái, +1 phải) nếu đang giơ khiên.</summary>
    public interface IHitGuard
    {
        /// <summary>Trả về true nếu chặn (tự phát hiệu ứng chặn).</summary>
        bool TryBlock(int attackerSide);
    }

    [NoAutoStaticsCleanup] // danh sách tự dọn qua OnEnable/OnDisable
    public class CombatTarget : MonoBehaviour, SON.Player.IBashTarget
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
        [Tooltip("Tự trượt khi bị đẩy lùi. Quái có EnemyController tắt mục này: bộ điều khiển quái tự lo va chạm.")]
        [SerializeField] bool driveKnockback = true;

        const float LockHintTime = 1.6f;

        const float BurnTick = 0.5f;
        const float KnockDecay = 10f;
        const float HomeDelay = 0.8f;
        const float HomeSpeed = 4f;
        float _knockVelocity, _homeTimer, _homeX;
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
        public bool IsStunned => Armor != null && Armor.IsStunned;
        /// <summary>Không nhận sát thương, trạng thái (Boss đang chuyển phase).</summary>
        public bool Invulnerable { get; set; }
        public bool RootableFlag { get => rootable; set => rootable = value; }
        IHitGuard _guard;
        /// <summary>Vận tốc đẩy lùi hiện tại (u/s), giảm dần.</summary>
        public float KnockVelocity => _knockVelocity;
        public bool DriveKnockback { get => driveKnockback; set => driveKnockback = value; }
        public bool TrainingDummy { get => trainingDummy; set => trainingDummy = value; }
        /// <summary>
        /// Luật chống ức chế (spec §5.2): hệ khắc chế mà SON chưa mở khóa; nhấp nháy ổ khóa màu hệ đó trên thanh giáp
        /// trong <see cref="LockHintRemaining"/> giây sau mỗi đòn đánh thử.
        /// </summary>
        public ElementType LockHint { get; private set; }
        public float LockHintRemaining { get; private set; }

        /// <summary>Mỗi đòn trúng (kể cả hấp thụ / dội bật).</summary>
        public event Action<CombatTarget, HitReport> Hit;
        public event Action<CombatTarget> Revived;
        /// <summary>Vừa vỡ giáp (để phát hiệu ứng vỡ theo hệ giáp).</summary>
        public event Action<CombatTarget> Shattered;
        /// <summary>Vừa bị trói chân.</summary>
        public event Action<CombatTarget> Rooted;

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
            _guard = GetComponent<IHitGuard>();
            _homeX = transform.position.x;
        }

        void OnEnable()
        {
            s_active.Add(this);
            SON.Player.BashTarget.Register(this);
        }

        void OnDisable()
        {
            s_active.Remove(this);
            SON.Player.BashTarget.Unregister(this);
        }

        // --- Tidal Bash chính thức (P3-04, spec §4.2): quái đang choáng là điểm Bash, bị hất ngược hướng phóng ---
        const float BashKnockDistance = 3.5f;
        const float RebashDelay = 0.5f;
        float _bashReadyAt;

        /// <summary>Đang sáng lên vì SON trong tầm Bash.</summary>
        public bool BashHighlighted { get; private set; }
        Vector2 SON.Player.IBashTarget.Position => Center;
        bool SON.Player.IBashTarget.CanBeBashed => isActiveAndEnabled && IsAlive && IsStunned && !Invulnerable && Time.time >= _bashReadyAt;
        void SON.Player.IBashTarget.SetHighlighted(bool on) => BashHighlighted = on;

        void SON.Player.IBashTarget.OnBashed(Vector2 launchDirection)
        {
            _bashReadyAt = Time.time + RebashDelay;
            float x = -launchDirection.x;
            int dir = Mathf.Abs(x) > 0.05f ? (x > 0f ? 1 : -1) : 0;
            if (dir != 0) Knockback(BashKnockDistance, dir);
            CombatFeed.Push(new FeedEntry { Position = Center + Vector2.up, Kind = FeedKind.Notice, Label = BashedLabel, Element = ElementType.Thuy, Time = Time.time });
        }

        const string BashedLabel = "Bật!";

        public HitReport TakeHit(ElementType attacker, float damage, bool critical) => TakeHit(attacker, damage, critical, 1f);

        public HitReport TakeHit(ElementType attacker, float damage, bool critical, float armorScale) => TakeHit(attacker, damage, critical, armorScale, 0);

        /// <summary>
        /// <paramref name="armorScale"/>: nhân riêng phần trừ giáp (Kỹ năng Nguyên Tố). <paramref name="attackerSide"/>: kẻ đánh đứng
        /// bên trái (−1) / phải (+1) mục tiêu, để khiên Tinh Anh chặn đòn phía trước; 0 = không xét (sóng nổ, đòn từ trên).
        /// </summary>
        public HitReport TakeHit(ElementType attacker, float damage, bool critical, float armorScale, int attackerSide)
        {
            if (!IsAlive) return default;
            if (Invulnerable) return Deflect(attacker, "MIỄN NHIỄM");
            if (attackerSide != 0 && _guard != null && _guard.TryBlock(attackerSide)) return Deflect(attacker, "CHẶN!");
            HitReport r = Armor.ApplyHit(attacker, damage, armorScale);
            r.Critical = critical;
            HitFlash = 0.1f;
            Push(r);
            Hit?.Invoke(this, r);
            if (r.Shattered) OnShattered();
            return r;
        }

        HitReport Deflect(ElementType attacker, string label)
        {
            var r = new HitReport { AttackerElement = attacker, Blocked = true };
            CombatFeed.Push(new FeedEntry { Position = Center, Kind = FeedKind.Blocked, Label = label, Element = attacker, Time = Time.time });
            Hit?.Invoke(this, r);
            return r;
        }

        /// <summary>Gắn khiên chặn đòn (vỏ Tinh Anh tự đăng ký lúc Awake).</summary>
        public void SetGuard(IHitGuard guard) => _guard = guard;

        /// <summary>Đổi hệ (quái Đột Biến): giáp giữ nguyên tỉ lệ.</summary>
        public void SetElement(ElementType e)
        {
            element = e;
            Armor?.SetElement(e);
        }

        /// <summary>Phá giáp tức thì, kèm sóng nổ (Hải Lưu Tịnh Hóa với giáp Hỏa).</summary>
        public bool ForceShatter(ElementType attacker)
        {
            if (!IsAlive || Invulnerable || !Armor.ForceShatter()) return false;
            HitFlash = 0.1f;
            CombatFeed.Push(new FeedEntry { Position = Center + Vector2.up, Kind = FeedKind.Shatter, Element = attacker, Time = Time.time });
            OnShattered();
            return true;
        }

        void OnShattered()
        {
            Shattered?.Invoke(this);
            ShatterWave();
        }

        /// <summary>Choáng ngắn (hất tung của Địa Chấn Hổ Phách).</summary>
        public void ApplyStun(float duration)
        {
            if (IsAlive && !Invulnerable) Armor.ApplyStun(duration);
        }

        /// <summary>Đẩy lùi <paramref name="distance"/> u theo hướng <paramref name="direction"/> (±1). Bị trói chân thì đứng yên.</summary>
        public void Knockback(float distance, int direction)
        {
            if (!IsAlive || Invulnerable || distance <= 0f || RootRemaining > 0f) return;
            // quãng trượt = v0 / decay
            _knockVelocity = direction * distance * KnockDecay;
            _homeTimer = HomeDelay;
        }

        /// <summary>Dập lửa (Thác Cuốn Xoáy).</summary>
        public void Extinguish()
        {
            BurnRemaining = 0f;
            _burnDps = _burnAccum = 0f;
        }

        /// <summary>Sát thương thẳng vào máu (sóng nổ, thiêu đốt).</summary>
        public void TakeTrueDamage(float amount, FeedKind kind)
        {
            if (!IsAlive || Invulnerable || amount <= 0f) return;
            Armor.ApplyTrueDamage(amount);
            CombatFeed.Push(new FeedEntry
            {
                Position = Center, Kind = kind, Value = amount, Element = element, Time = Time.time,
            });
            DamageNumbers.Spawn(Center + Vector2.up * 0.6f, amount, kind == FeedKind.Burn ? Elements.Color(ElementType.Hoa) : CoreColor);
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
            if (!IsAlive || Invulnerable) return;
            _burnDps = Mathf.Max(_burnDps, dps);
            BurnRemaining = Mathf.Max(BurnRemaining, duration);
        }

        public void ApplySlow(float amount, float duration)
        {
            if (!IsAlive) return;
            SlowAmount = Mathf.Max(SlowAmount, amount);
            SlowRemaining = Mathf.Max(SlowRemaining, duration);
        }

        /// <summary>Báo người chơi cần hệ <paramref name="counter"/> (chưa mở khóa) mới phá được giáp này.</summary>
        public void ShowLockHint(ElementType counter)
        {
            LockHint = counter;
            LockHintRemaining = LockHintTime;
        }

        public void SetSize(Vector2 bodySize) => size = bodySize;

        /// <summary>Đặt lại chỗ đứng gốc (quái trở về sau khi SON hồi sinh).</summary>
        public void SetHome(Vector3 position)
        {
            transform.position = position;
            _homeX = position.x;
        }

        public void ApplyRoot(float duration)
        {
            if (!IsAlive || !rootable || Invulnerable) return;
            bool fresh = RootRemaining <= 0f;
            RootRemaining = Mathf.Max(RootRemaining, duration);
            _knockVelocity = 0f;
            if (fresh) Rooted?.Invoke(this);
        }

        void Update()
        {
            if (Armor == null) return;
            float dt = Time.deltaTime;
            HitFlash = Mathf.Max(0f, HitFlash - dt);
            if (LockHintRemaining > 0f && (LockHintRemaining -= dt) <= 0f) LockHint = ElementType.None;

            if (!IsAlive)
            {
                if (!trainingDummy) return;
                _deadTimer += dt;
                if (_deadTimer >= respawnDelay) Revive();
                return;
            }

            Armor.Tick(dt);
            if (RootRemaining > 0f) RootRemaining -= dt;
            UpdateKnockback(dt);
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

        void UpdateKnockback(float dt)
        {
            Vector3 p = transform.position;
            if (!driveKnockback)
            {
                // quái tự di chuyển (EnemyController đọc KnockVelocity); ở đây chỉ giảm dần
                _knockVelocity -= _knockVelocity * Mathf.Min(1f, KnockDecay * dt);
                if (Mathf.Abs(_knockVelocity) < 0.05f) _knockVelocity = 0f;
                return;
            }
            if (_knockVelocity != 0f)
            {
                p.x += _knockVelocity * dt;
                _knockVelocity -= _knockVelocity * Mathf.Min(1f, KnockDecay * dt);
                if (Mathf.Abs(_knockVelocity) < 0.05f) _knockVelocity = 0f;
            }
            else if (trainingDummy && p.x != _homeX)
            {
                // hình nộm tự trôi về chỗ cũ
                if ((_homeTimer -= dt) > 0f) return;
                p.x = Mathf.MoveTowards(p.x, _homeX, HomeSpeed * dt);
            }
            else return;
            transform.position = p;
        }

        public void Revive()
        {
            _deadTimer = 0f;
            BurnRemaining = SlowRemaining = RootRemaining = 0f;
            LockHintRemaining = 0f;
            LockHint = ElementType.None;
            SlowAmount = 0f;
            Invulnerable = false;
            HitFlash = 0f;
            _burnDps = _burnAccum = 0f;
            Armor.ResetFull();
            _knockVelocity = 0f;
            Vector3 p = transform.position;
            p.x = _homeX;
            transform.position = p;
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

            // số sát thương pixel (pool): vàng = đúng hệ khắc, hồng = lõi trần, xám tím = bị khắc, màu hệ + = hấp thụ
            Vector3 at = Center + Vector2.up * 0.6f;
            if (kind == FeedKind.Absorb)
                DamageNumbers.Spawn(at, r.Outcome.ArmorHeal, Elements.Color(element), false, '+');
            else
                DamageNumbers.Spawn(at, r.Outcome.HpDamage + r.Outcome.ArmorDamage, NumberColor(r), r.Critical);
        }

        static readonly Color CoreColor = new Color(0.957f, 0.549f, 0.749f);   // #f48cbf Hoa Kháng Thể
        static readonly Color CounterColor = new Color(1f, 0.827f, 0.416f);    // #ffd36a Ánh Sáng Lõi
        static readonly Color ResistColor = new Color(0.545f, 0.525f, 0.776f); // #8b86c6 Sương Khí Quyển
        static readonly Color PlainColor = new Color(0.92f, 0.92f, 0.96f);

        static Color NumberColor(in HitReport r) =>
            r.Outcome.BareCore ? CoreColor
            : r.Outcome.Relation == ElementRelation.Counter ? CounterColor
            : r.Outcome.Relation == ElementRelation.Resisted ? ResistColor
            : PlainColor;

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
