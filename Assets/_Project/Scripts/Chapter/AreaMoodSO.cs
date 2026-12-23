using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Không khí của một khu ở một trạng thái (hoang tàn hoặc đã hồi sinh): ánh sáng, sương, gió, tia nắng, màu tổng.</summary>
    [CreateAssetMenu(menuName = "SON/Area Mood")]
    public class AreaMoodSO : ScriptableObject
    {
        [Header("Ánh sáng")]
        [ColorUsage(false, true)] public Color ambient = new Color(0.6f, 0.6f, 0.7f);
        [ColorUsage(false, true)] public Color sun = new Color(1f, 0.8f, 0.6f);
        [Tooltip("Hướng tới nguồn sáng chính.")] public Vector3 sunDirection = new Vector3(-0.5f, 0.8f, 0.35f);
        [ColorUsage(false, true)] public Color rim = new Color(0.4f, 0.35f, 0.3f);
        [Tooltip("Ánh sáng quanh người SON.")][ColorUsage(false, true)] public Color self = new Color(0.4f, 0.3f, 0.22f);
        public float selfRadius = 7f;
        [Header("Không khí")]
        public Color fog = new Color(0.5f, 0.4f, 0.5f);
        [Range(0f, 1f)] public float mist = 0.35f;
        public Color ray = new Color(1f, 0.85f, 0.65f);
        [Range(0f, 1f)] public float rays = 0.3f;
        public Color backdrop = Color.white;
        [Header("Gió")]
        [Min(0f)] public float wind = 1f;
        public float windDirection = 1f;
        [Min(0f)] public float gust = 0.6f;
        [Tooltip("Lá, bụi tung lên khi SON lướt, đáp đất.")] public Color leafA = Color.white, leafB = Color.white;
        [Header("Màu tổng")]
        public float exposure = 0f;
        public float contrast = 6f;
        public float saturation = 6f;
        [Range(0f, 1f)] public float vignette = 0.28f;
        [Min(0f)] public float bloom = 0.7f;
        [Min(0f)] public float bloomThreshold = 0.92f;
    }
}
