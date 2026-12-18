using System;
using SON.Core;
using UnityEngine;

namespace SON.Combat
{
    /// <summary>
    /// P2-05: hệ SON đang cầm và các hệ đã mở khóa (spec §5.4). Đổi hệ không độ trễ:
    /// chọn thẳng (phím 1–5 theo vòng Tương Sinh: 1 Mộc, 2 Hỏa, 3 Thổ, 4 Kim, 5 Thủy) hoặc xoay vòng Q/E, LB/RB.
    /// Hệ chưa mở khóa bị bỏ qua khi xoay vòng.
    /// </summary>
    public class ElementalStance
    {
        public ElementType Current { get; private set; }
        public int UnlockedMask { get; private set; }

        /// <summary>(hệ cũ, hệ mới).</summary>
        public event Action<ElementType, ElementType> Changed;

        public ElementalStance(ElementType start, int unlockedMask)
        {
            UnlockedMask = unlockedMask;
            Current = IsUnlocked(start) ? start : FirstUnlocked();
        }

        public bool IsUnlocked(ElementType e) => e != ElementType.None && (UnlockedMask & Elements.Bit(e)) != 0;

        public void Unlock(ElementType e)
        {
            UnlockedMask |= Elements.Bit(e);
            if (Current == ElementType.None) Select(e);
        }

        public void SetUnlocked(int mask)
        {
            UnlockedMask = mask;
            if (!IsUnlocked(Current)) Set(FirstUnlocked());
        }

        /// <summary>Chọn thẳng một hệ; trả về false nếu hệ chưa mở khóa.</summary>
        public bool Select(ElementType e)
        {
            if (!IsUnlocked(e)) return false;
            Set(e);
            return true;
        }

        /// <summary>Chọn theo số thứ tự trên vòng Tương Sinh (0..4 = phím 1..5).</summary>
        public bool SelectSlot(int slot) => Select(Elements.FromSynergyIndex(slot));

        /// <summary>Xoay vòng: +1 theo chiều Tương Sinh (E/RB), −1 ngược lại (Q/LB).</summary>
        public ElementType Cycle(int direction)
        {
            if (UnlockedMask == 0) return Current;
            ElementType e = Current == ElementType.None ? ElementType.Thuy : Current;
            for (int i = 0; i < Elements.Count; i++)
            {
                e = direction >= 0 ? Elements.SynergyNext(e) : Elements.SynergyPrevious(e);
                if (IsUnlocked(e)) break;
            }
            Set(e);
            return Current;
        }

        ElementType FirstUnlocked()
        {
            for (int i = 0; i < Elements.Count; i++)
            {
                var e = Elements.FromSynergyIndex(i);
                if (IsUnlocked(e)) return e;
            }
            return ElementType.None;
        }

        void Set(ElementType e)
        {
            if (e == Current) return;
            var old = Current;
            Current = e;
            Changed?.Invoke(old, e);
        }
    }

    /// <summary>
    /// Bánh xe Ngũ Hành (giữ LT/Tab): 5 cánh xếp theo vòng Tương Sinh chiều kim đồng hồ, Mộc ở đỉnh.
    /// </summary>
    public static class ElementWheel
    {
        /// <summary>Hướng (đơn vị) của cánh thứ <paramref name="slot"/> trên bánh xe.</summary>
        public static Vector2 SlotDirection(int slot)
        {
            float a = (90f - slot * 72f) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        /// <summary>Cánh gần hướng cần nhất; None nếu cần chưa đẩy quá vùng chết.</summary>
        public static ElementType Pick(Vector2 stick, float deadZone)
        {
            if (stick.sqrMagnitude < deadZone * deadZone) return ElementType.None;
            float best = float.NegativeInfinity;
            int bestSlot = 0;
            Vector2 d = stick.normalized;
            for (int i = 0; i < Elements.Count; i++)
            {
                float dot = Vector2.Dot(d, SlotDirection(i));
                if (dot > best)
                {
                    best = dot;
                    bestSlot = i;
                }
            }
            return Elements.FromSynergyIndex(bestSlot);
        }
    }
}
