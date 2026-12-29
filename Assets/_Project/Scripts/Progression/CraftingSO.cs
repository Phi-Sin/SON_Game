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

    public enum ToolKind { Heal, Rage, Skin, Mist, Spikes, Resin, Spores }

    /// <summary>Một món đồ nghề: thuốc, bẫy hoặc lọ ném.</summary>
    [Serializable]
    public struct ToolItem
    {
        public string id, displayName, description;
        public ToolKind kind;
        public Color color;
        [Tooltip("Hồi máu: phần máu tối đa. Cuồng Lực, Da Đá: phần cộng / trừ. Sương: Spirit mỗi giây. Bẫy: hệ số sát thương (lọ: mỗi giây).")]
        public float value;
        [Tooltip("Thời gian tác dụng (giây).")]
        public float duration;
        [Tooltip("Bẫy nằm chờ bao lâu (giây).")]
        public float lifetime;
        public Recipe recipe;
    }

    /// <summary>Một Ấn Ngũ Hành: bậc 1 có khi chinh phục nguyên tố, bậc 2 và 3 rèn ở lò hoặc đền phép.</summary>
    [Serializable]
    public struct SealLine
    {
        public SON.Core.ElementType element;
        public string title;
        /// <summary>Hiệu ứng riêng của bậc 3; {0} là <see cref="value"/> × <see cref="shown"/>.</summary>
        public string perk;
        /// <summary>Nơi con hai màu của vùng đang đứng.</summary>
        public string source;
        public float shown, value;
        public Recipe second, third;
        public string PerkText => string.Format(perk, value * shown);
    }

    /// <summary>Một công trình ở căn cứ: giá dựng và điều có ích nó cho mãi về sau.</summary>
    [Serializable]
    public struct ValleySite
    {
        public SON.Core.ElementType element;
        public string title;
        [TextArea] public string description;
        [Tooltip("Lời tả công dụng, {0} là con số.")]
        public string perk;
        [Tooltip("Số viết trong lời tả nhân với chừng này (0,1 thành 10%).")]
        public float shown;
        public float value;
        public Recipe recipe;
        public string PerkText => string.Format(perk, value * shown);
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
        public ToolItem[] tools;
        [Tooltip("Mang tối đa bao nhiêu mỗi loại.")]
        public int toolMax = 3;
        public ValleySite[] sites = Array.Empty<ValleySite>();
        [Header("Ấn Ngũ Hành (spec §6.2 nhánh 3)")]
        public SealLine[] seals = Array.Empty<SealLine>();
        [Tooltip("Bậc 2: phần Linh Lực được bớt và phần tầm chiêu được thêm")]
        public float sealThrift = 0.2f, sealReach = 0.15f;
        public const int SealMax = 3;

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
        public SealLine Seal(SON.Core.ElementType e) { for (int i = 0; i < seals.Length; i++) if (seals[i].element == e) return seals[i]; return default; }
        /// <summary>Cờ đã hạ Bacterian hai hệ của vùng: điều kiện rèn ấn lên bậc 3.</summary>
        public static string SealTrophy(SON.Core.ElementType e) => "mutant_" + e.ToString().ToLowerInvariant();
        public static string SiteFlag(SON.Core.ElementType e) => "site_" + e.ToString().ToLowerInvariant();
        public ValleySite Site(SON.Core.ElementType e) { for (int i = 0; i < sites.Length; i++) if (sites[i].element == e) return sites[i]; return default; }
        public Recipe Shrine(string area) { for (int i = 0; i < shrines.Length; i++) if (shrines[i].area == area) return shrines[i].recipe; return default; }
        public GearLine Gear(GearSlot s) { for (int i = 0; i < gear.Length; i++) if (gear[i].slot == s) return gear[i]; return default; }
        public float GearValue(GearSlot s, int tier) { GearLine g = Gear(s); return g.values == null ? 0f : g.values[Mathf.Clamp(tier, 1, Tiers.Max) - 1]; }
    }
}
