using SON.Core;

namespace SON.Combat
{
    /// <summary>5 Phản Ứng Ngũ Hành của chuỗi Tương Sinh (spec §5.3).</summary>
    public enum SynergyReaction
    {
        None = 0,
        /// <summary>Mộc → Hỏa: Hỏa Thiêu Lâm.</summary>
        Wildfire = 1,
        /// <summary>Hỏa → Thổ: Dung Nham Kết Thạch.</summary>
        MagmaForge = 2,
        /// <summary>Thổ → Kim: Tinh Luyện Bạc Sắc.</summary>
        TemperedEdge = 3,
        /// <summary>Kim → Thủy: Ngưng Sương Hồi Năng.</summary>
        Condense = 4,
        /// <summary>Thủy → Mộc: Tưới Mầm Hồi Sinh.</summary>
        BloomMend = 5,
    }

    /// <summary>
    /// P2-04: theo dõi Cộng Hưởng Tương Sinh. Mỗi đòn trúng báo hệ vừa dùng; nếu hệ này đứng ngay sau hệ của đòn trúng trước
    /// trên vòng Tương Sinh và cách nhau không quá cửa sổ 4 s thì kích phản ứng. Chuỗi nối tiếp được: đi trọn vòng ra đủ 5 phản ứng.
    /// </summary>
    public class SynergyTracker
    {
        float _window;

        public ElementType LastElement { get; private set; }
        public float LastHitTime { get; private set; } = float.NegativeInfinity;
        public SynergyReaction LastReaction { get; private set; }
        public float LastReactionTime { get; private set; } = float.NegativeInfinity;
        /// <summary>Số phản ứng liên tiếp trong chuỗi hiện tại.</summary>
        public int ChainLength { get; private set; }

        public SynergyTracker(float window) => _window = window;

        public void SetWindow(float window) => _window = window;

        /// <summary>Thời gian còn lại để đổi sang hệ kế tiếp; 0 nếu cửa sổ đã đóng.</summary>
        public float WindowRemaining(float now) =>
            LastElement == ElementType.None ? 0f : System.Math.Max(0f, _window - (now - LastHitTime));

        /// <summary>Hệ nên đổi sang để kích phản ứng kế tiếp.</summary>
        public ElementType NextInChain => Elements.SynergyNext(LastElement);

        public SynergyReaction RegisterHit(ElementType element, float now)
        {
            if (element == ElementType.None) return SynergyReaction.None;
            bool inWindow = now - LastHitTime <= _window;
            var reaction = SynergyReaction.None;
            if (inWindow && Elements.IsSynergyTransition(LastElement, element))
            {
                reaction = ReactionFor(LastElement, element);
                ChainLength++;
                LastReaction = reaction;
                LastReactionTime = now;
            }
            else if (!inWindow || element != LastElement)
            {
                ChainLength = 0;
            }
            LastElement = element;
            LastHitTime = now;
            return reaction;
        }

        public void Reset()
        {
            LastElement = ElementType.None;
            LastHitTime = float.NegativeInfinity;
            ChainLength = 0;
        }

        public static SynergyReaction ReactionFor(ElementType from, ElementType to)
        {
            if (!Elements.IsSynergyTransition(from, to)) return SynergyReaction.None;
            return from switch
            {
                ElementType.Moc => SynergyReaction.Wildfire,
                ElementType.Hoa => SynergyReaction.MagmaForge,
                ElementType.Tho => SynergyReaction.TemperedEdge,
                ElementType.Kim => SynergyReaction.Condense,
                ElementType.Thuy => SynergyReaction.BloomMend,
                _ => SynergyReaction.None,
            };
        }

        public static string DisplayName(SynergyReaction r) => r switch
        {
            SynergyReaction.Wildfire => "Hỏa Thiêu Lâm",
            SynergyReaction.MagmaForge => "Dung Nham Kết Thạch",
            SynergyReaction.TemperedEdge => "Tinh Luyện Bạc Sắc",
            SynergyReaction.Condense => "Ngưng Sương Hồi Năng",
            SynergyReaction.BloomMend => "Tưới Mầm Hồi Sinh",
            _ => "",
        };
    }
}
