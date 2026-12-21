using SON.VFX;
using UnityEngine;

namespace SON.Traversal
{
    /// <summary>
    /// Thông số kỹ năng di chuyển ngoài phần vật lý của motor (P3-02..03): sóng chấn của Đập Đất, Cột Hổ Phách,
    /// hiệu ứng Nhảy Kép Nở Hoa và dây leo. Mặc định: Data/Player/TraversalAbilities_Default.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "SON/Traversal/Traversal Abilities", fileName = "TraversalAbilities")]
    public class TraversalAbilitySO : ScriptableObject
    {
        [Header("Đập Đất Địa Chấn (sóng chấn khi chạm đất)")]
        [Tooltip("Bề rộng sóng chấn quanh chân SON (phá sàn nứt, đánh quái).")]
        [Min(0.5f)] public float slamWidth = 5f;
        [Tooltip("Chiều cao vùng sóng chấn tính từ chân.")]
        [Min(0.2f)] public float slamHeight = 2.2f;
        [Tooltip("Sát thương (× sát thương đòn thường), hệ Thổ, đi dưới vỏ chắn.")]
        [Min(0f)] public float slamDamage = 1.2f;
        [Tooltip("Hệ số trừ giáp.")]
        [Min(0f)] public float slamArmorScale = 1.5f;
        [Tooltip("Làm quái choáng (vỡ vỏ chắn mặt đất, spec §4.2).")]
        [Min(0f)] public float slamStun = 0.8f;
        public VfxClipSO slamVfx;
        [Tooltip("Hiệu ứng khi phá sàn nứt.")]
        public VfxClipSO breakVfx;

        [Header("Dựng Cột Hổ Phách")]
        [Tooltip("Cột cao nhất (thấp hơn nếu trần thấp).")]
        [Min(1f)] public float pillarHeight = 5f;
        [Min(0.5f)] public float pillarWidth = 2f;
        [Tooltip("Thời gian cột trồi lên hết (chậm hơn SON bật lên để không kẹt).")]
        [Min(0.05f)] public float pillarRiseTime = 0.4f;
        [Tooltip("Cột đứng được bao lâu rồi lún xuống.")]
        [Min(0.5f)] public float pillarLifetime = 6f;
        [Min(0.05f)] public float pillarSinkTime = 0.35f;
        [Tooltip("Hồi chiêu giữa hai lần dựng cột.")]
        [Min(0f)] public float pillarCooldown = 1.2f;
        [Tooltip("SON bật cao hơn đỉnh cột chừng này rồi đáp xuống.")]
        [Min(0f)] public float pillarLaunchExtra = 0.7f;
        [Tooltip("Vật liệu cột (hình giữ chỗ).")]
        public Material pillarMaterial;
        public VfxClipSO pillarVfx;

        [Header("Mộc")]
        [Tooltip("Nở hoa dưới chân mỗi lần nhảy trên không.")]
        public VfxClipSO bloomJumpVfx;
        [Tooltip("Lóe lên khi dây leo móc vào nụ hoa.")]
        public VfxClipSO latchVfx;
        [Tooltip("Vật liệu dây leo (hình giữ chỗ).")]
        public Material ropeMaterial;
        [Min(0.02f)] public float ropeWidth = 0.14f;

        [Header("Thủy")]
        [Tooltip("Bọt nước khi xuống nước.")]
        public VfxClipSO splashVfx;
        [Tooltip("Vệt nước khi Lướt Nước.")]
        public VfxClipSO hydroDashVfx;

        [Header("Hỏa")]
        [Tooltip("Cánh hoa xòe khi bắt đầu Lướt Khí Nóng.")]
        public VfxClipSO glideVfx;
        [Tooltip("Chân Hỏa bùng nắng: bán kính sóng lửa quanh SON.")]
        [Min(0.5f)] public float solarRadius = 3.2f;
        [Tooltip("Sát thương (× đòn thường), hệ Hỏa.")]
        [Min(0f)] public float solarDamage = 1f;
        [Min(0f)] public float solarArmorScale = 1.2f;
        public VfxClipSO solarVfx;
        [Tooltip("Hơi nước khi dung nham nguội thành đá.")]
        public VfxClipSO lavaCoolVfx;
        [Tooltip("Vật liệu phiến đá nguội (hình giữ chỗ).")]
        public Material lavaCrustMaterial;

        [Header("Nhặt kỹ năng / cổng")]
        public VfxClipSO pickupVfx;
        public VfxClipSO deniedVfx;
    }
}
