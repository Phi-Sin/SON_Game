using UnityEngine;

namespace SON.Player
{
    /// <summary>
    /// Toàn bộ thông số Game Feel của SON (spec §4.1). Không hardcode trong code di chuyển:
    /// mọi giá trị đọc từ asset này (mặc định: Data/Player/MovementTuning_Default.asset).
    /// Đơn vị: unit (1 u = 16 px), giây.
    /// </summary>
    [CreateAssetMenu(menuName = "SON/Player/Movement Tuning", fileName = "MovementTuning")]
    public class MovementTuningSO : ScriptableObject
    {
        [Header("Chạy (spec §4.1)")]
        [Min(0.1f)] public float maxRunSpeed = 7.5f;
        [Tooltip("Thời gian từ đứng yên tới tốc độ tối đa.")]
        [Min(0.001f)] public float accelerationTime = 0.08f;
        [Tooltip("Thời gian từ tốc độ tối đa về 0 khi thả phím (cũng dùng khi đổi hướng).")]
        [Min(0.001f)] public float decelerationTime = 0.06f;
        [Tooltip("Hệ số gia tốc khi đang trên không (1 = như mặt đất).")]
        [Range(0f, 1f)] public float airControl = 0.85f;

        [Header("Nhảy biến thiên")]
        [Tooltip("Độ cao khi nhấn ngắn.")]
        [Min(0.1f)] public float minJumpHeight = 2.2f;
        [Tooltip("Độ cao khi giữ phím nhảy.")]
        [Min(0.1f)] public float maxJumpHeight = 4.5f;
        [Tooltip("Thời gian lên tới đỉnh khi giữ nhảy (chưa tính apex hang). Quyết định trọng lực gốc.")]
        [Min(0.05f)] public float timeToApex = 0.4f;
        [Tooltip("Thời gian tha thứ sau khi rời mép nền vẫn nhảy được.")]
        [Min(0f)] public float coyoteTime = 0.11f;
        [Tooltip("Nhấn nhảy sớm trước khi chạm đất trong khoảng này vẫn được tính.")]
        [Min(0f)] public float jumpBufferTime = 0.12f;

        [Header("Trọng lực")]
        [Tooltip("Ngưỡng |vận tốc dọc| để coi là đang ở đỉnh cú nhảy.")]
        [Min(0f)] public float apexVelocityThreshold = 1.5f;
        [Tooltip("Phần trăm trọng lực giảm ở đỉnh (0.4 = giảm 40%).")]
        [Range(0f, 0.95f)] public float apexGravityReduction = 0.4f;
        [Tooltip("Nhân trọng lực lúc bắt đầu rơi (ngoài vùng đỉnh).")]
        [Min(1f)] public float fastFallMultiplier = 1.45f;
        [Tooltip("Nhân trọng lực tối đa khi đã rơi đủ lâu: rơi càng cao càng nặng.")]
        [Min(1f)] public float maxFallGravityMultiplier = 2.4f;
        [Tooltip("Thời gian rơi để trọng lực tăng từ fastFallMultiplier lên maxFallGravityMultiplier.")]
        [Min(0.01f)] public float fallGravityRampTime = 0.6f;
        [Tooltip("Tốc độ rơi tối đa.")]
        [Min(1f)] public float maxFallSpeed = 28f;

        [Header("Va chạm")]
        [Tooltip("Hộp va chạm của SON (sprite 40×56 px = 2.5×3.5 u, hitbox hẹp hơn một chút).")]
        public Vector2 colliderSize = new Vector2(1.5f, 3.2f);
        [Tooltip("Ledge corner correction tối đa (spec: 4–6 px = 0.25–0.375 u).")]
        [Range(0f, 0.5f)] public float ledgeCorrection = 0.375f;

        /// <summary>Trọng lực gốc (dương, hướng xuống).</summary>
        public float Gravity => JumpMath.Gravity(maxJumpHeight, timeToApex);

        /// <summary>Vận tốc bật nhảy để đạt đúng maxJumpHeight (đã tính apex hang).</summary>
        public float JumpVelocity =>
            JumpMath.LaunchVelocity(maxJumpHeight, Gravity, apexVelocityThreshold, apexGravityReduction);

        /// <summary>Vận tốc tối đa còn lại khi thả nhảy sớm, để cú nhảy ngắn đạt đúng minJumpHeight.</summary>
        public float JumpCutVelocity =>
            JumpMath.LaunchVelocity(Mathf.Min(minJumpHeight, maxJumpHeight), Gravity, apexVelocityThreshold, apexGravityReduction);

        public float Acceleration => maxRunSpeed / accelerationTime;
        public float Deceleration => maxRunSpeed / decelerationTime;

        void OnValidate()
        {
            if (minJumpHeight > maxJumpHeight) minJumpHeight = maxJumpHeight;
        }
    }
}
