using SON.Core;
using UnityEngine;

namespace SON.Combat
{
    /// <summary>Báo cáo một đòn đánh lên <see cref="ElementalArmor"/>.</summary>
    public struct HitReport
    {
        public DamageOutcome Outcome;
        /// <summary>Đòn này làm vỡ giáp (Kích Hệ Phá Giáp).</summary>
        public bool Shattered;
        public bool Killed;
        public bool Critical;
        /// <summary>Bị khiên chặn (quái Tinh Anh đánh từ phía trước) hoặc mục tiêu đang miễn nhiễm (Boss chuyển phase): không trừ gì.</summary>
        public bool Blocked;
        public ElementType AttackerElement;
    }

    /// <summary>
    /// P2-03: thanh Giáp Nguyên Tố + Máu Lõi của một Bacterian (spec §5.2). Logic thuần, chạy được trong EditMode test.
    /// Giáp về 0 → Kích Hệ Phá Giáp: choáng, lộ lõi trần (×1.75 mọi đòn). Hết choáng chờ một lúc thì giáp mọc lại.
    /// Quái không hệ (giáp tối đa 0) nhận sát thương thường ×1.
    /// </summary>
    public class ElementalArmor
    {
        readonly CombatTuningSO _t;
        float _recoverTimer;
        bool _recovering;

        public ElementType Element { get; private set; }
        public float MaxArmor { get; private set; }
        public float Armor { get; private set; }
        public float MaxHp { get; private set; }
        public float Hp { get; private set; }
        public float StunRemaining { get; private set; }
        /// <summary>Máu không xuống dưới mức này (Boss: ngưỡng phase kế tiếp, để một đòn không nhảy qua phase).</summary>
        public float HpFloor { get; set; }

        public bool HasArmor => MaxArmor > 0f;
        public bool IsBroken => HasArmor && Armor <= 0f;
        public bool IsStunned => StunRemaining > 0f;
        public bool IsDead => Hp <= 0f;
        public float ArmorFraction => HasArmor ? Armor / MaxArmor : 0f;
        public float HpFraction => MaxHp > 0f ? Hp / MaxHp : 0f;

        public ElementalArmor(ElementType element, float maxArmor, float maxHp, CombatTuningSO tuning)
        {
            _t = tuning;
            Element = element;
            MaxArmor = element == ElementType.None ? 0f : Mathf.Max(0f, maxArmor);
            MaxHp = Mathf.Max(1f, maxHp);
            ResetFull();
        }

        public void ResetFull()
        {
            Armor = MaxArmor;
            Hp = MaxHp;
            StunRemaining = 0f;
            _recovering = false;
            _recoverTimer = 0f;
        }

        /// <summary>Đổi hệ (quái Đột Biến). Giáp giữ nguyên tỉ lệ.</summary>
        public void SetElement(ElementType element) => Element = element;

        public HitReport ApplyHit(ElementType attacker, float damage) => ApplyHit(attacker, damage, 1f);

        /// <summary>
        /// <paramref name="armorScale"/> nhân riêng phần trừ giáp (Kỹ năng Nguyên Tố phá giáp nhanh nhất, spec §5.4).
        /// </summary>
        public HitReport ApplyHit(ElementType attacker, float damage, float armorScale)
        {
            var r = new HitReport { AttackerElement = attacker };
            if (IsDead) return r;

            if (!HasArmor)
            {
                r.Outcome = new DamageOutcome { Relation = ElementRelation.Neutral, HpDamage = damage };
            }
            else
            {
                r.Outcome = DamageResolver.Resolve(attacker, Element, damage, IsBroken, _t);
                r.Outcome.ArmorDamage *= armorScale;
                if (r.Outcome.ArmorHeal > 0f) Armor = Mathf.Min(MaxArmor, Armor + r.Outcome.ArmorHeal);
                if (r.Outcome.ArmorDamage > 0f && Armor > 0f)
                {
                    Armor = Mathf.Max(0f, Armor - r.Outcome.ArmorDamage);
                    if (Armor <= 0f) r.Shattered = Shatter();
                }
            }

            Hp = Mathf.Max(HpFloor, Hp - r.Outcome.HpDamage);
            r.Killed = IsDead;
            return r;
        }

        /// <summary>Sát thương thẳng vào máu, bỏ qua giáp (sóng nổ Phá Giáp, thiêu đốt).</summary>
        public bool ApplyTrueDamage(float amount)
        {
            if (IsDead || amount <= 0f) return false;
            Hp = Mathf.Max(HpFloor, Hp - amount);
            return IsDead;
        }

        /// <summary>Phá giáp tức thì (Hải Lưu Tịnh Hóa đánh vào giáp Hỏa). Trả về true nếu vừa vỡ.</summary>
        public bool ForceShatter()
        {
            if (IsDead || !HasArmor || IsBroken) return false;
            Armor = 0f;
            return Shatter();
        }

        /// <summary>Giáp mọc đầy ngay, hết choáng (Boss sang phase mới).</summary>
        public void RefillArmor()
        {
            Armor = MaxArmor;
            StunRemaining = 0f;
            _recovering = false;
            _recoverTimer = 0f;
        }

        /// <summary>Choáng ngắn (hất tung, đẩy lùi) mà không vỡ giáp.</summary>
        public void ApplyStun(float duration)
        {
            if (!IsDead) StunRemaining = Mathf.Max(StunRemaining, duration);
        }

        bool Shatter()
        {
            StunRemaining = _t.shatterStun;
            _recovering = false;
            _recoverTimer = _t.shatterStun + _t.armorRecoverDelay;
            return true;
        }

        public void Tick(float dt)
        {
            if (IsDead) return;
            if (StunRemaining > 0f) StunRemaining = Mathf.Max(0f, StunRemaining - dt);
            if (!IsBroken && !_recovering) return;

            if (_recoverTimer > 0f)
            {
                _recoverTimer -= dt;
                if (_recoverTimer <= 0f) _recovering = true;
                return;
            }
            Armor = Mathf.Min(MaxArmor, Armor + MaxArmor * _t.armorRecoverPerSecond * dt);
            if (Armor >= MaxArmor) _recovering = false;
        }
    }
}
