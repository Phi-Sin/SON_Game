using System;
using SON.Core;
using Unity.Scripting.LifecycleManagement;

namespace SON.Traversal
{
    /// <summary>
    /// Kỹ năng di chuyển mở khóa theo vùng (spec §3.3, §4.2). Nguyên tố mở khóa đi kèm được giữ riêng trong
    /// <see cref="AbilitySet.ElementMask"/>.
    /// </summary>
    [Flags]
    public enum Ability
    {
        None = 0,
        /// <summary>Lướt ngang (có từ đầu).</summary>
        Dash = 1 << 0,
        /// <summary>Bám &amp; bật tường từ tính (Vùng 1, Kim).</summary>
        WallCling = 1 << 1,
        /// <summary>Móc Dây Leo (Vùng 2, Mộc).</summary>
        VineGrapple = 1 << 2,
        /// <summary>Nhảy Kép Nở Hoa: nhảy thêm trên không (Vùng 2, Mộc).</summary>
        BloomJump = 1 << 3,
        /// <summary>Đập Đất Địa Chấn (Vùng 3, Thổ).</summary>
        SeismicSlam = 1 << 4,
        /// <summary>Dựng Cột Hổ Phách (Vùng 3, Thổ).</summary>
        AmberPillar = 1 << 5,
        /// <summary>Bật Bóng Nước 360° (Vùng 4, Thủy).</summary>
        TidalBash = 1 << 6,
        /// <summary>Lặn Sâu &amp; Lướt Nước (Vùng 4, Thủy; P3-04).</summary>
        HydroDash = 1 << 7,
        /// <summary>Cánh Hoa Lướt Khí Nóng (Vùng 5, Hỏa; P3-05).</summary>
        ThermalGlide = 1 << 8,
        /// <summary>Chân Hỏa Hoàn Mỹ (Vùng 5, Hỏa; P3-05).</summary>
        SolarAwakening = 1 << 9,
    }

    [NoAutoStaticsCleanup] // chỉ có bảng hằng
    public static class Abilities
    {
        public const Ability All = Ability.Dash | Ability.WallCling | Ability.VineGrapple | Ability.BloomJump |
                                   Ability.SeismicSlam | Ability.AmberPillar | Ability.TidalBash | Ability.HydroDash |
                                   Ability.ThermalGlide | Ability.SolarAwakening;

        static readonly Ability[] s_order =
        {
            Ability.Dash, Ability.WallCling, Ability.VineGrapple, Ability.BloomJump, Ability.SeismicSlam,
            Ability.AmberPillar, Ability.TidalBash, Ability.HydroDash, Ability.ThermalGlide, Ability.SolarAwakening,
        };

        public static int Count => s_order.Length;
        public static Ability At(int i) => s_order[i];

        public static string DisplayName(Ability a) => a switch
        {
            Ability.Dash => "Lướt",
            Ability.WallCling => "Bám Tường Từ Tính",
            Ability.VineGrapple => "Móc Dây Leo",
            Ability.BloomJump => "Nhảy Kép Nở Hoa",
            Ability.SeismicSlam => "Đập Đất Địa Chấn",
            Ability.AmberPillar => "Dựng Cột Hổ Phách",
            Ability.TidalBash => "Tidal Bash",
            Ability.HydroDash => "Lặn Sâu & Lướt Nước",
            Ability.ThermalGlide => "Lướt Khí Nóng",
            Ability.SolarAwakening => "Chân Hỏa Hoàn Mỹ",
            _ => "",
        };

        /// <summary>Nguyên tố đi kèm kỹ năng trong ma trận khóa–chìa (để hiện "Cần ...").</summary>
        public static ElementType Element(Ability a) => a switch
        {
            Ability.WallCling => ElementType.Kim,
            Ability.VineGrapple or Ability.BloomJump => ElementType.Moc,
            Ability.SeismicSlam or Ability.AmberPillar => ElementType.Tho,
            Ability.TidalBash or Ability.HydroDash => ElementType.Thuy,
            Ability.ThermalGlide or Ability.SolarAwakening => ElementType.Hoa,
            _ => ElementType.None,
        };
    }

    /// <summary>
    /// P3-01: bộ kỹ năng đã mở khóa của SON + các nguyên tố đã có. Thuần C# để test EditMode;
    /// <see cref="PlayerAbilities"/> giữ một bản và áp vào motor / chiến đấu. Lưu ở SaveSystem (P4-01).
    /// </summary>
    public sealed class AbilitySet
    {
        public Ability Abilities { get; private set; }
        public int ElementMask { get; private set; }
        public event Action Changed;

        public AbilitySet(Ability abilities, int elementMask)
        {
            Abilities = abilities;
            ElementMask = elementMask;
        }

        public bool Has(Ability a) => a != Ability.None && (Abilities & a) == a;
        public bool HasElement(ElementType e) => e != ElementType.None && (ElementMask & Elements.Bit(e)) != 0;

        /// <summary>Thêm kỹ năng và nguyên tố. Trả về true nếu có gì mới.</summary>
        public bool Grant(Ability a, int elementMask)
        {
            Ability na = Abilities | a;
            int nm = ElementMask | elementMask;
            if (na == Abilities && nm == ElementMask) return false;
            Abilities = na;
            ElementMask = nm;
            Changed?.Invoke();
            return true;
        }

        public void Revoke(Ability a)
        {
            if ((Abilities & a) == 0) return;
            Abilities &= ~a;
            Changed?.Invoke();
        }

        public void Set(Ability a, int elementMask)
        {
            if (a == Abilities && elementMask == ElementMask) return;
            Abilities = a;
            ElementMask = elementMask;
            Changed?.Invoke();
        }
    }
}
