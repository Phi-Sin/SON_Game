using SON.Core;
using UnityEngine;

namespace SON.Traversal
{
    /// <summary>
    /// Bộ kỹ năng bắt đầu (P3-01): phòng thử dùng bản "chỉ Tàn Hỏa + Lướt" để thử khóa–chìa, phòng khác mở hết.
    /// Khi có SaveSystem (P4-01) save ghi đè lên.
    /// </summary>
    [CreateAssetMenu(menuName = "SON/Traversal/Ability Loadout", fileName = "AbilityLoadout")]
    public class AbilityLoadoutSO : ScriptableObject
    {
        public Ability abilities = Ability.Dash;
        public ElementType[] elements = { ElementType.Hoa };

        public int ElementMask
        {
            get
            {
                int m = 0;
                if (elements != null) foreach (var e in elements) m |= Elements.Bit(e);
                return m;
            }
        }
    }
}
