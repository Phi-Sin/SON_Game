namespace SON.Core
{
    /// <summary>Quan hệ khi hệ <c>A</c> đánh hệ <c>B</c> (spec §9.3).</summary>
    public enum ElementRelation
    {
        Neutral = 0,
        /// <summary>A khắc B: phá giáp nhanh.</summary>
        Counter = 1,
        /// <summary>A trùng B: Bacterian hấp thụ.</summary>
        SameElement = 2,
        /// <summary>B khắc A: đòn bị dội bật.</summary>
        Resisted = 3,
        /// <summary>Đổi hệ đúng vòng Tương Sinh (dùng cho chuỗi phản ứng, không dùng cho sát thương).</summary>
        Synergy = 4,
    }
}
