using UnityEngine;

namespace SON.Progression
{
    /// <summary>Bảy bậc trang bị và màu khung: không màu → xanh lá → xanh dương → tím → vàng → đỏ → bảy màu xoay vòng.</summary>
    public static class Tiers
    {
        public const int Max = 7;
        static readonly Color[] s_colors =
        { new Color(0.72f, 0.7f, 0.74f), new Color(0.42f, 0.85f, 0.42f), new Color(0.36f, 0.62f, 1f), new Color(0.72f, 0.42f, 0.98f), new Color(1f, 0.8f, 0.28f), new Color(0.98f, 0.3f, 0.26f) };
        static readonly string[] s_names = { "Tàn Tích", "Bạc Rèn", "Ngọc Rễ", "Tinh Thạch", "Ngọc Trai", "Hắc Diện", "Thần Hoa" };

        public static string Name(int tier) => s_names[Mathf.Clamp(tier, 1, Max) - 1];
        /// <summary>Màu khung của bậc; bậc 7 đổi màu liên tục theo thời gian thực.</summary>
        public static Color Color(int tier) => tier >= Max ? Hue(Time.unscaledTime * 0.25f) : s_colors[Mathf.Clamp(tier, 1, Max - 1) - 1];
        public static Color Hue(float t) => UnityEngine.Color.HSVToRGB(Mathf.Repeat(t, 1f), 0.62f, 1f);
    }
}
