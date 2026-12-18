using UnityEngine;

namespace SON.Core
{
    /// <summary>
    /// Luật Ngũ Hành dạng hàm thuần (spec §5.1, §9.3), không cấp phát, dùng chung cho ScriptableObject, UI và test.
    /// Ngôi sao Tương Khắc: Kim → Mộc → Thổ → Thủy → Hỏa → Kim.
    /// Vòng Tương Sinh: Mộc → Hỏa → Thổ → Kim → Thủy → Mộc.
    /// </summary>
    public static class Elements
    {
        public const int Count = 5;

        /// <summary>Hệ mà <paramref name="e"/> khắc.</summary>
        public static ElementType Counters(ElementType e) => e switch
        {
            ElementType.Kim => ElementType.Moc,
            ElementType.Moc => ElementType.Tho,
            ElementType.Tho => ElementType.Thuy,
            ElementType.Thuy => ElementType.Hoa,
            ElementType.Hoa => ElementType.Kim,
            _ => ElementType.None,
        };

        /// <summary>Hệ khắc được <paramref name="e"/> (hệ cần dùng để phá giáp quái hệ <paramref name="e"/>).</summary>
        public static ElementType CounteredBy(ElementType e) => e switch
        {
            ElementType.Moc => ElementType.Kim,
            ElementType.Tho => ElementType.Moc,
            ElementType.Thuy => ElementType.Tho,
            ElementType.Hoa => ElementType.Thuy,
            ElementType.Kim => ElementType.Hoa,
            _ => ElementType.None,
        };

        /// <summary>Hệ kế tiếp trên vòng Tương Sinh.</summary>
        public static ElementType SynergyNext(ElementType e) => e switch
        {
            ElementType.Moc => ElementType.Hoa,
            ElementType.Hoa => ElementType.Tho,
            ElementType.Tho => ElementType.Kim,
            ElementType.Kim => ElementType.Thuy,
            ElementType.Thuy => ElementType.Moc,
            _ => ElementType.None,
        };

        /// <summary>Hệ đứng trước trên vòng Tương Sinh.</summary>
        public static ElementType SynergyPrevious(ElementType e) => e switch
        {
            ElementType.Hoa => ElementType.Moc,
            ElementType.Tho => ElementType.Hoa,
            ElementType.Kim => ElementType.Tho,
            ElementType.Thuy => ElementType.Kim,
            ElementType.Moc => ElementType.Thuy,
            _ => ElementType.None,
        };

        /// <summary>Thứ tự trên vòng Tương Sinh bắt đầu từ Mộc (0..4) = phím 1..5; −1 nếu None.</summary>
        public static int SynergyIndex(ElementType e) => e switch
        {
            ElementType.Moc => 0,
            ElementType.Hoa => 1,
            ElementType.Tho => 2,
            ElementType.Kim => 3,
            ElementType.Thuy => 4,
            _ => -1,
        };

        public static ElementType FromSynergyIndex(int i) => (((i % Count) + Count) % Count) switch
        {
            0 => ElementType.Moc,
            1 => ElementType.Hoa,
            2 => ElementType.Tho,
            3 => ElementType.Kim,
            _ => ElementType.Thuy,
        };

        /// <summary>Quan hệ khi <paramref name="attacker"/> đánh <paramref name="defender"/> (O(1)).</summary>
        public static ElementRelation Evaluate(ElementType attacker, ElementType defender)
        {
            if (attacker == ElementType.None || defender == ElementType.None) return ElementRelation.Neutral;
            if (attacker == defender) return ElementRelation.SameElement;
            if (Counters(attacker) == defender) return ElementRelation.Counter;
            if (Counters(defender) == attacker) return ElementRelation.Resisted;
            return ElementRelation.Neutral;
        }

        public static bool IsSynergyTransition(ElementType previous, ElementType next) =>
            previous != ElementType.None && SynergyNext(previous) == next;

        public static string DisplayName(ElementType e) => e switch
        {
            ElementType.Kim => "Kim",
            ElementType.Moc => "Mộc",
            ElementType.Tho => "Thổ",
            ElementType.Thuy => "Thủy",
            ElementType.Hoa => "Hỏa",
            _ => "Vô hệ",
        };

        /// <summary>Màu hệ theo bảng màu chuẩn spec §8.3.</summary>
        public static Color Color(ElementType e) => e switch
        {
            ElementType.Kim => new Color32(0xdd, 0xe3, 0xea, 0xff),
            ElementType.Moc => new Color32(0x5d, 0xb5, 0x36, 0xff),
            ElementType.Tho => new Color32(0xd6, 0xa3, 0x5c, 0xff),
            ElementType.Thuy => new Color32(0x38, 0xae, 0xe6, 0xff),
            ElementType.Hoa => new Color32(0xf4, 0x8a, 0x22, 0xff),
            _ => new Color32(0x8b, 0x86, 0xc6, 0xff),
        };

        /// <summary>Bit của hệ trong mặt nạ mở khóa.</summary>
        public static int Bit(ElementType e) => e == ElementType.None ? 0 : 1 << (int)e;

        public const int AllMask = (1 << 1) | (1 << 2) | (1 << 3) | (1 << 4) | (1 << 5);
    }
}
