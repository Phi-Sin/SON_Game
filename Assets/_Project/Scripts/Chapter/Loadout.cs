using SON.Combat;
using SON.Core;
using SON.Progression;
using SON.Traversal;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Mọi thao tác chế tạo và trang bị của SON: rèn và nâng vũ khí, nâng giáp, pha thuốc, đổi món đang cầm, khảm nguyên tố.
    /// Giao diện chỉ gọi vào đây; luật (đủ nguyên liệu, đã mở khóa) không nằm ở giao diện.
    /// </summary>
    public static class Loadout
    {
        /// <summary>Vật chỉ cần sở hữu (tim boss): nhặt được một lần là có mãi.</summary>
        public static bool Owns(ResourceSO r) =>
            r == null || WorldState.Has("own_" + r.id) || (PlayerInventory.Current != null && PlayerInventory.Current.Count(r) > 0);

        public static int Have(ResourceSO r) => PlayerInventory.Current != null ? PlayerInventory.Current.Count(r) : 0;

        public static bool CanPay(in Recipe r)
        {
            if (!r.Exists || PlayerInventory.Current == null || !Owns(r.keep)) return false;
            if (r.costs != null) for (int i = 0; i < r.costs.Length; i++) if (Have(r.costs[i].item) < r.costs[i].count) return false;
            return true;
        }

        public static bool Pay(in Recipe r)
        {
            if (!CanPay(r)) return false;
            if (r.keep != null) WorldState.Set("own_" + r.keep.id);
            if (r.costs != null) for (int i = 0; i < r.costs.Length; i++) PlayerInventory.Current.Spend(r.costs[i].item, r.costs[i].count);
            return true;
        }

        // ---------- vũ khí ----------

        /// <summary>Bậc hiện có của vũ khí; 0 = chưa rèn.</summary>
        public static int WeaponTier(string id) { WeaponSave s = WorldState.Data.Weapon(id); return s != null ? s.tier : 0; }

        /// <summary>Giá của bước kế tiếp (rèn mới hoặc lên bậc). Rèn mới và bậc 2 cần thêm món quái riêng của vũ khí đó.</summary>
        public static Recipe WeaponCost(WeaponSO w)
        {
            CraftingSO c = CraftingSO.Current;
            int tier = WeaponTier(w.id);
            if (tier >= c.weaponRecipes.Length) return default;
            Recipe r = c.weaponRecipes[tier];
            ResourceSO trait = tier < 2 ? c.Trait(w) : null;
            if (trait == null) return r;
            var costs = new ItemCost[r.costs.Length + 1];
            costs[0] = new ItemCost { item = trait, count = 1 };
            r.costs.CopyTo(costs, 1);
            r.costs = costs;
            return r;
        }

        public static bool UpgradeWeapon(WeaponSO w)
        {
            if (!Pay(WeaponCost(w))) return false;
            WeaponSave s = WorldState.Data.Weapon(w.id);
            if (s == null) WorldState.Data.weapons.Add(new WeaponSave { id = w.id });
            else if (++s.tier >= 2) WorldState.Set("weapon_tier2");
            Apply();
            return true;
        }

        public static bool Equipped(WeaponSO w) => (w.ranged ? WorldState.Data.ranged : WorldState.Data.melee) == w.id;

        public static bool Equip(WeaponSO w)
        {
            if (WeaponTier(w.id) == 0 || Equipped(w)) return false;
            if (w.ranged) WorldState.Data.ranged = w.id; else WorldState.Data.melee = w.id;
            Apply();
            return true;
        }

        public static bool Conquered(ElementType e) => PlayerAbilities.Current != null && PlayerAbilities.Current.Set != null && PlayerAbilities.Current.Set.HasElement(e);

        /// <summary>Khảm nguyên tố đã chinh phục kế tiếp vào vũ khí.</summary>
        public static bool NextInlay(WeaponSO w)
        {
            WeaponSave s = WorldState.Data.Weapon(w.id);
            if (s == null || !WorldState.Has(WorldState.Inlay)) return false;
            for (int i = 1; i < 6; i++)
            {
                var e = (ElementType)((s.element + i) % 6);
                if (e == ElementType.None || !Conquered(e)) continue;
                s.element = (int)e;
                Apply();
                return true;
            }
            return false;
        }

        // ---------- giáp ----------

        public static int GearTier(GearSlot s) => Mathf.Clamp(WorldState.Data.gear[(int)s], 1, Tiers.Max);

        public static Recipe GearCost(GearSlot s)
        {
            GearLine g = CraftingSO.Current.Gear(s);
            int tier = GearTier(s);
            return g.recipes != null && tier < g.recipes.Length ? g.recipes[tier] : default;
        }

        public static bool UpgradeGear(GearSlot s)
        {
            if (!Pay(GearCost(s))) return false;
            WorldState.Data.gear[(int)s]++;
            Apply();
            return true;
        }

        // ---------- ấn ngũ hành ----------

        /// <summary>Bậc ấn của một nguyên tố; 0 = chưa chinh phục.</summary>
        public static int SealTier(ElementType e) => Conquered(e) ? Mathf.Clamp(WorldState.Data.seals[(int)e], 1, CraftingSO.SealMax) : 0;

        /// <summary>Bậc 3 cần đã hạ con hai màu của vùng đó.</summary>
        public static bool SealReady(ElementType e) => SealTier(e) != 2 || WorldState.Has(CraftingSO.SealTrophy(e));

        public static Recipe SealCost(ElementType e)
        {
            SealLine s = CraftingSO.Current.Seal(e);
            return SealTier(e) switch { 1 => s.second, 2 => s.third, _ => default };
        }

        public static bool UpgradeSeal(ElementType e)
        {
            if (!SealReady(e) || !Pay(SealCost(e))) return false;
            WorldState.Data.seals[(int)e]++;
            Apply();
            return true;
        }

        // ---------- thuốc và bẫy ----------

        public static bool Brew(int tool)
        {
            ToolItem[] all = CraftingSO.Current.tools;
            if (tool < 0 || tool >= all.Length || WorldState.Data.tools[tool] >= CraftingSO.Current.toolMax || !Pay(all[tool].recipe)) return false;
            WorldState.Data.tools[tool]++;
            return true;
        }

        /// <summary>Gán một món vào phím 1..4 (key 0..3). Món đang ở phím khác thì hai phím đổi chỗ cho nhau.</summary>
        public static void Assign(int key, int tool)
        {
            int[] q = WorldState.Data.quick;
            for (int i = 0; i < q.Length; i++) if (q[i] == tool) q[i] = q[key];
            q[key] = tool;
        }

        // ---------- đưa vào nhân vật ----------

        /// <summary>Phần thưởng của một công trình căn cứ: 0 khi chưa dựng.</summary>
        public static float Perk(ElementType e) => CraftingSO.Current != null && WorldState.Has(CraftingSO.SiteFlag(e)) ? CraftingSO.Current.Site(e).value : 0f;

        /// <summary>Đưa vũ khí, chỉ số giáp và phần thưởng căn cứ trong save vào SON.</summary>
        public static void Apply()
        {
            GameFlow.ApplyWeapon();
            PlayerHealth p = PlayerHealth.Current;
            CraftingSO c = CraftingSO.Current;
            if (p == null || p.Vitals == null || c == null) return;
            var combat = p.GetComponent<PlayerCombat>();
            float V(GearSlot s) => c.GearValue(s, GearTier(s));
            p.Vitals.SetCaps(combat.Tuning.playerMaxHp + V(GearSlot.Body), combat.Tuning.playerMaxSpirit + V(GearSlot.Head) + Perk(ElementType.Hoa));
            p.DamageTaken = 1f - V(GearSlot.Arms) * 0.01f;
            p.KnockbackTaken = 1f - V(GearSlot.Legs) * 0.01f;
            combat.GearDamage = (1f + V(GearSlot.Gloves) * 0.01f) * (1f + Perk(ElementType.Kim));
            combat.CooldownScale = 1f - Perk(ElementType.Tho);
            for (int i = 0; i < c.seals.Length; i++)
            {
                SealLine s = c.seals[i];
                int t = SealTier(s.element);
                combat.SetSeal(s.element, new SealPower { thrift = t >= 2 ? c.sealThrift : 0f, reach = t >= 2 ? c.sealReach : 0f, special = t >= 3 ? s.value : 0f });
            }
            // "hồi nhanh hơn 25%" = thời gian chờ chia cho 1,25
            if (p.Motor != null) p.Motor.DashCooldownScale = 1f / (1f + V(GearSlot.Boots) * 0.01f);
        }
    }
}
