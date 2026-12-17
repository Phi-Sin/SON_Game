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
        [Min(0.01f)] public float fallGravityRampTime = 0.7f;
        [Tooltip("Tốc độ rơi tối đa.")]
        [Min(1f)] public float maxFallSpeed = 40f;

        [Header("Bám tường & bật tường (P1-07, Kim cơ bản)")]
        [Tooltip("Tốc độ trượt xuống tối đa khi đang bám tường (trượt chậm, không tốn stamina).")]
        [Min(0f)] public float wallSlideSpeed = 2.5f;
        [Tooltip("Độ cao của cú bật tường khi giữ nhảy.")]
        [Min(0.1f)] public float wallJumpHeight = 3.6f;
        [Tooltip("Vận tốc ngang bật ra khỏi tường.")]
        [Min(0f)] public float wallJumpHorizontalSpeed = 7.5f;
        [Tooltip("Sau khi bật tường, bỏ qua phím ngang trong khoảng này để SON kịp rời tường.")]
        [Min(0f)] public float wallJumpControlLock = 0.14f;
        [Tooltip("Vừa rời tường trong khoảng này vẫn bật tường được (coyote của tường).")]
        [Min(0f)] public float wallCoyoteTime = 0.1f;

        [Header("Dash (P1-07)")]
        [Tooltip("Quãng đường một cú dash.")]
        [Min(0.1f)] public float dashDistance = 4.5f;
        [Tooltip("Thời gian một cú dash (bay ngang, không trọng lực).")]
        [Min(0.02f)] public float dashDuration = 0.16f;
        [Tooltip("Thời gian hồi dash (spec §4.2: 0.5 s). Chạm đất, bám tường hoặc Bash thì hồi ngay.")]
        [Min(0f)] public float dashCooldown = 0.5f;

        [Header("Tidal Bash (P1-08, prototype)")]
        [Tooltip("Bán kính tìm mục tiêu Bash quanh tâm SON.")]
        [Min(0.1f)] public float bashRadius = 3.5f;
        [Tooltip("Tỉ lệ thời gian khi ngắm Bash (0.15 = chậm 85%).")]
        [Range(0.01f, 1f)] public float bashTimeScale = 0.15f;
        [Tooltip("Giữ ngắm tối đa (giây thực), hết giờ thì tự phóng.")]
        [Min(0.1f)] public float bashMaxHoldTime = 1.2f;
        [Tooltip("Vận tốc phóng ra sau Bash.")]
        [Min(1f)] public float bashLaunchSpeed = 30f;
        [Tooltip("Sau khi phóng, giữ quán tính bằng cách bỏ qua phím ngang trong khoảng này.")]
        [Min(0f)] public float bashControlLock = 0.25f;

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

        /// <summary>Vận tốc bật lên khi bật tường để đạt đúng wallJumpHeight.</summary>
        public float WallJumpVelocity =>
            JumpMath.LaunchVelocity(wallJumpHeight, Gravity, apexVelocityThreshold, apexGravityReduction);

        public float DashSpeed => dashDistance / dashDuration;

        public float Acceleration => maxRunSpeed / accelerationTime;
        public float Deceleration => maxRunSpeed / decelerationTime;

        void OnValidate()
        {
            if (minJumpHeight > maxJumpHeight) minJumpHeight = maxJumpHeight;
        }
    }
}
