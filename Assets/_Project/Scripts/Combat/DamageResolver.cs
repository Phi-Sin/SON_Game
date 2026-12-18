using SON.Core;

namespace SON.Combat
{
    /// <summary>Kết quả tính sát thương của một đòn lên một mục tiêu có giáp nguyên tố.</summary>
    public struct DamageOutcome
    {
        public ElementRelation Relation;
        /// <summary>Sát thương vào giáp (dương) — đã nhân hệ số.</summary>
        public float ArmorDamage;
        /// <summary>Giáp hồi lại do hấp thụ (cùng hệ).</summary>
        public float ArmorHeal;
        /// <summary>Sát thương vào máu lõi.</summary>
        public float HpDamage;
        /// <summary>Đòn rơi vào lõi trần (giáp đã vỡ).</summary>
        public bool BareCore;
    }

    /// <summary>
    /// P2-02: bảng hệ số spec §5.2. Hàm thuần: cùng đầu vào luôn cùng kết quả, không cấp phát.
    /// </summary>
    public static class DamageResolver
    {
        public static DamageOutcome Resolve(ElementType attacker, ElementType defender, float damage, bool armorBroken, CombatTuningSO t)
        {
            var o = new DamageOutcome { Relation = Elements.Evaluate(attacker, defender) };
            if (armorBroken)
            {
                // Lõi trần: mọi đòn ×1.75, không còn giáp để trừ hay hấp thụ
                o.BareCore = true;
                o.HpDamage = damage * t.bareCoreMultiplier;
                return o;
            }

            switch (o.Relation)
            {
                case ElementRelation.Counter:
                    o.ArmorDamage = damage * t.counterArmor;
                    o.HpDamage = damage * t.counterHp;
                    break;
                case ElementRelation.SameElement:
                    o.ArmorHeal = damage * t.sameArmorHeal;
                    o.HpDamage = damage * t.sameHp;
                    break;
                case ElementRelation.Resisted:
                    o.ArmorDamage = damage * t.resistedArmor;
                    o.HpDamage = damage * t.resistedHp;
                    break;
                default:
                    o.ArmorDamage = damage * t.neutralArmor;
                    o.HpDamage = damage * t.neutralHp;
                    break;
            }
            return o;
        }
    }
}
