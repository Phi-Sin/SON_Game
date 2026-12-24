using System;
using SON.Combat;
using UnityEngine;

namespace SON.Progression
{
    public enum GearSlot { Head, Body, Arms, Gloves, Legs, Boots }

    [Serializable]
    public struct ItemCost
    {
        public ResourceSO item;
        [Min(1)] public int count;
    }

    /// <summary>Giá của một lần nâng: món tiêu hao, và món chỉ cần đang có (tim boss không mất đi).</summary>
    [Serializable]
    public struct Recipe
    {
        public ItemCost[] costs;
        public ResourceSO keep;
        public bool Exists => (costs != null && costs.Length > 0) || keep != null;
    }

    /// <summary>Một món trong sáu món giáp: một chỉ số duy nhất tăng dần qua bảy bậc.</summary>
    [Serializable]
    public struct GearLine
    {
        public GearSlot slot;
        public string displayName;
        [Tooltip("Tên chỉ số và cách viết số, vd. \"Máu tối đa +{0:0}\".")]
        public string stat;
        [Tooltip("Giá trị ở bậc 1..7.")]
        public float[] values;
        [Tooltip("recipes[i] = giá để lên bậc i + 1; phần tử 0 bỏ trống.")]
        public Recipe[] recipes;
    }

    [Serializable]
    public struct ShrineCost
    {
        public string area;
        public Recipe recipe;
    }

    /// <summary>
    /// Bảng chế tạo tuyến tính của cả game: vũ khí và sáu món giáp chỉ có một đường đi lên, bậc 1 → 7. Không có nhánh chọn,
    /// không có chỉ số ngẫu nhiên. Tạo bằng <c>ArsenalTable</c> (Editor); asset nằm ở <c>Resources/Crafting</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "SON/Progression/Crafting")]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public class CraftingSO : ScriptableObject
    {
        public WeaponSO[] weapons;
        [Tooltip("Món quái riêng của từng vũ khí, cùng thứ tự với weapons: cần thêm khi rèn mới và lên bậc 2.")]
        public ResourceSO[] weaponTraits;
        [Tooltip("Nhân sát thương / tốc độ đánh ở bậc 1..7.")]
        public float[] weaponPower;
        public float[] weaponSpeed;
        [Tooltip("weaponRecipes[0] = rèn mới một món bậc 1; [i] = lên bậc i + 1.")]
        public Recipe[] weaponRecipes;
        public GearLine[] gear;
        public ShrineCost[] shrines;

        static CraftingSO s_current;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_current = null;
        public static CraftingSO Current => s_current != null ? s_current : s_current = Resources.Load<CraftingSO>("Crafting");

        public WeaponSO Weapon(string id)
        {
            for (int i = 0; i < weapons.Length; i++) if (weapons[i].id == id) return weapons[i];
            return null;
        }

        public ResourceSO Trait(WeaponSO w) { int i = Array.IndexOf(weapons, w); return i >= 0 && i < weaponTraits.Length ? weaponTraits[i] : null; }
        public GearLine Gear(GearSlot s) { for (int i = 0; i < gear.Length; i++) if (gear[i].slot == s) return gear[i]; return default; }
        public float GearValue(GearSlot s, int tier) { GearLine g = Gear(s); return g.values == null ? 0f : g.values[Mathf.Clamp(tier, 1, Tiers.Max) - 1]; }
    }
}
