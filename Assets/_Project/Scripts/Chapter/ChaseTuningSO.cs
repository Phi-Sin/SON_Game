using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Số liệu chung của năm Thử Thách Đền. Tốc độ riêng từng đền nằm ở bản đồ (Tools/son-levels/den.mjs).</summary>
    [CreateAssetMenu(menuName = "SON/Chapter/Chase Tuning")]
    public class ChaseTuningSO : ScriptableObject
    {
        [Tooltip("Thứ đuổi theo không bao giờ tụt lại xa hơn chừng này (u): chạy nhanh vẫn thấy nó sau lưng.")]
        [Min(4f)] public float leash = 19f;
        [Tooltip("Như trên, khi nó dâng từ dưới lên: khung hình thấp hơn nên phải sát hơn mới nhìn thấy.")]
        [Min(4f)] public float leashUp = 12.5f;
        [Tooltip("Thời gian lấy đà lúc mới bắt đầu (s).")]
        [Min(0f)] public float rampUp = 1.6f;
        [Tooltip("Lọt vào sâu chừng này (u) mới tính là bị bắt.")]
        [Min(0f)] public float grace = 0.5f;
        [Tooltip("Dưới tỉ lệ máu này thì đưa về cửa đền luôn, trong đền không ai ngã xuống cả.")]
        [Range(0f, 1f)] public float mercy = 0.3f;
        [Tooltip("Mỗi đền chia thành chừng này chặng. Bị bắt thì làm lại từ đầu chặng, không phải từ cửa đền.")]
        [Min(1)] public int stages = 4;
        [Tooltip("Làm lại, hoặc vừa dính gai, thì nó lùi ra xa chừng này (u).")]
        [Min(1f)] public float breather = 17f;
        [Min(1f)] public float breatherUp = 11.5f;
        [Tooltip("Rút đi nhanh chừng này (u/s) sau khi lấy được Hạt Sương.")]
        [Min(1f)] public float retreat = 22f;
        [Header("Cảm giác")]
        [Tooltip("Ở gần hơn chừng này (u) thì rung và ồn hết cỡ.")]
        [Min(1f)] public float near = 14f;
        [Range(0f, 0.5f)] public float shake = 0.13f;
        [Min(0.2f)] public float roarEvery = 1.5f;
        [Range(0f, 1f)] public float roarVolume = 0.85f;
        [Min(0f)] public float debris = 46f;

        public float Leash(Vector2 dir) => dir.y > 0f ? leashUp : leash;
        public float Breather(Vector2 dir) => dir.y > 0f ? breatherUp : breather;
    }
}
