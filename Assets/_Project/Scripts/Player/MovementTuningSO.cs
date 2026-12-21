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

        [Header("Nhảy trên không (nhảy đôi / nhảy ba)")]
        [Tooltip("Số lần nhảy thêm khi đang trên không: 1 = nhảy đôi, 2 = nhảy ba. Hồi khi chạm đất, bám tường hoặc Bash.")]
        [Range(0, 3)] public int maxAirJumps = 2;
        [Tooltip("Độ cao mỗi lần nhảy trên không khi giữ nhảy.")]
        [Min(0.1f)] public float airJumpHeight = 3.2f;

        [Header("Bám & leo tường (giữ Ctrl)")]
        [Tooltip("Tốc độ leo lên khi bám tường và giữ phím lên.")]
        [Min(0f)] public float climbUpSpeed = 5f;
        [Tooltip("Tốc độ tụt xuống khi bám tường và giữ phím xuống.")]
        [Min(0f)] public float climbDownSpeed = 7f;
        [Tooltip("Leo tới mép trên của tường thì bật lên độ cao này để trèo qua mép.")]
        [Min(0f)] public float mantleHeight = 1.3f;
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
        [Min(0.1f)] public float dashDistance = 9f;
        [Tooltip("Thời gian một cú dash (bay ngang, không trọng lực).")]
        [Min(0.02f)] public float dashDuration = 0.25f;
        [Tooltip("Thời gian hồi dash (Phi chốt 1 s, spec gốc 0.5 s). Bash hồi ngay; chạm đất / bám tường chỉ trả lại lượt dash trên không.")]
        [Min(0f)] public float dashCooldown = 1f;
        [Tooltip("Bật thì chạm đất cũng xóa thời gian hồi (như spec gốc).")]
        public bool landingResetsDashCooldown = false;

        [Header("Tidal Bash (P1-08, chính thức từ P3-04)")]
        [Tooltip("Bán kính tìm mục tiêu Bash quanh tâm SON.")]
        [Min(0.1f)] public float bashRadius = 4.5f;
        [Tooltip("Tỉ lệ thời gian khi ngắm Bash (0.15 = chậm 85%).")]
        [Range(0.01f, 1f)] public float bashTimeScale = 0.15f;
        [Tooltip("Giữ ngắm tối đa (giây thực), hết giờ thì tự phóng.")]
        [Min(0.1f)] public float bashMaxHoldTime = 1.2f;
        [Tooltip("Vận tốc phóng ra sau Bash.")]
        [Min(1f)] public float bashLaunchSpeed = 30f;
        [Tooltip("Sau khi phóng, giữ quán tính bằng cách bỏ qua phím ngang trong khoảng này.")]
        [Min(0f)] public float bashControlLock = 0.25f;

        [Header("Vine Grapple — Móc Dây Leo (P3-02, Mộc)")]
        [Tooltip("Tầm tìm nụ hoa neo quanh tâm SON, cũng là độ dài dây tối đa.")]
        [Min(1f)] public float grappleRadius = 10f;
        [Tooltip("Dây ngắn nhất khi thu dây (giữ lên).")]
        [Min(0.5f)] public float grappleMinRope = 2.5f;
        [Tooltip("Lúc móc, dây ngắn lại còn tỉ lệ này của khoảng cách để giật SON vào quỹ đạo con lắc.")]
        [Range(0.5f, 1f)] public float grappleSnap = 0.9f;
        [Tooltip("Tốc độ dây thu về độ dài đó.")]
        [Min(0.5f)] public float grappleSnapSpeed = 10f;
        [Tooltip("Gia tốc ngang khi giữ trái / phải lúc đu (đẩy con lắc).")]
        [Min(0f)] public float grappleSwingAcceleration = 16f;
        [Tooltip("Nhân trọng lực lúc đu.")]
        [Min(0.1f)] public float grappleGravityScale = 1f;
        [Tooltip("Hao đà mỗi giây lúc đu (0 = không hao).")]
        [Range(0f, 2f)] public float grappleDamping = 0.05f;
        [Tooltip("Tốc độ thu / thả dây khi giữ lên / xuống.")]
        [Min(0f)] public float grappleReelSpeed = 6f;
        [Tooltip("Tốc độ đu tối đa.")]
        [Min(1f)] public float grappleMaxSpeed = 26f;
        [Tooltip("Buông dây (thả nút) thì đà nhân thêm hệ số này.")]
        [Min(1f)] public float grappleReleaseBoost = 1.12f;
        [Tooltip("Sau khi buông, bỏ qua phím ngang trong khoảng này để giữ đà văng.")]
        [Min(0f)] public float grappleReleaseLock = 0.18f;
        [Tooltip("Nhảy khi đang đu: độ cao bật lên tối thiểu.")]
        [Min(0.1f)] public float grappleJumpHeight = 2.4f;

        [Header("Seismic Slam — Đập Đất Địa Chấn (P3-03, Thổ)")]
        [Tooltip("Khựng lại giữa không trung trước khi lao xuống.")]
        [Min(0f)] public float slamWindup = 0.09f;
        [Tooltip("Tốc độ lao xuống.")]
        [Min(5f)] public float slamSpeed = 34f;

        [Header("Nước — Lặn Sâu & Lướt Nước (P3-04, Thủy)")]
        [Tooltip("Tốc độ bơi tối đa.")]
        [Min(0.1f)] public float swimSpeed = 5f;
        [Tooltip("Gia tốc bơi (u/s²).")]
        [Min(0.1f)] public float swimAcceleration = 24f;
        [Tooltip("Rơi xuống nước: giữ lại phần vận tốc này (nước hãm lại).")]
        [Range(0f, 1f)] public float waterEntryDamping = 0.35f;
        [Tooltip("Chưa biết Lặn Sâu: nổi với tâm thấp hơn mặt nước bấy nhiêu u.")]
        [Min(0f)] public float floatDepth = 0.35f;
        [Tooltip("Độ cứng của lực nổi kéo SON về mức nổi (1/s).")]
        [Min(0.1f)] public float floatSpring = 8f;
        [Tooltip("Nhảy khỏi mặt nước cao bấy nhiêu u.")]
        [Min(0.1f)] public float waterJumpHeight = 4f;
        [Tooltip("Khoảng lướt nước (Hydro Dash) theo mọi hướng.")]
        [Min(0.1f)] public float hydroDashDistance = 6f;
        [Min(0.02f)] public float hydroDashDuration = 0.26f;
        [Min(0f)] public float hydroDashCooldown = 0.35f;
        [Tooltip("Lướt nước vọt khỏi mặt nước: nhân vận tốc lúc ra khỏi nước.")]
        [Min(1f)] public float hydroDashExitBoost = 1.15f;

        [Header("Thermal Glide — Lướt Khí Nóng (P3-05, Hỏa)")]
        [Tooltip("Tốc độ rơi tối đa khi lướt.")]
        [Min(0.1f)] public float glideFallSpeed = 2.4f;
        [Tooltip("Tốc độ ngang tối đa khi lướt.")]
        [Min(0.1f)] public float glideSpeed = 8.5f;
        [Tooltip("Hệ số trọng lực khi lướt.")]
        [Range(0.05f, 1f)] public float glideGravityScale = 0.35f;
        [Tooltip("Tốc độ bay lên tối đa trong luồng khí nóng.")]
        [Min(0.1f)] public float glideRiseSpeed = 9f;
        [Tooltip("Chân Hỏa Hoàn Mỹ: trên không giữ lên + Dash, bùng nắng bật lên cao bấy nhiêu u (mỗi lần lên không một lần).")]
        [Min(0.1f)] public float solarBurstHeight = 8f;

        [Header("Va chạm")]
        [Tooltip("Hộp va chạm của SON (sprite 40×56 px = 2.5×3.5 u, hitbox hẹp hơn một chút).")]
        public Vector2 colliderSize = new Vector2(1.5f, 3.2f);
        [Tooltip("Ledge corner correction tối đa (spec: 4–6 px = 0.25–0.375 u).")]
        [Range(0f, 0.5f)] public float ledgeCorrection = 0.375f;
        [Tooltip("Bậc thấp hơn mức này thì đi bộ tự bước lên/xuống, không coi là tường (4 px = 0.25 u). Hợp với mép địa hình pixel lởm chởm.")]
        [Range(0f, 0.5f)] public float stepHeight = 0.25f;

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

        public float AirJumpVelocity =>
            JumpMath.LaunchVelocity(airJumpHeight, Gravity, apexVelocityThreshold, apexGravityReduction);

        public float MantleVelocity =>
            JumpMath.LaunchVelocity(Mathf.Max(0.05f, mantleHeight), Gravity, apexVelocityThreshold, apexGravityReduction);

        public float GrappleJumpVelocity =>
            JumpMath.LaunchVelocity(grappleJumpHeight, Gravity, apexVelocityThreshold, apexGravityReduction);

        /// <summary>Vận tốc bật thẳng lên để lên cao <paramref name="height"/> (Cột Hổ Phách).</summary>
        public float LaunchVelocityFor(float height) =>
            JumpMath.LaunchVelocity(Mathf.Max(0.05f, height), Gravity, apexVelocityThreshold, apexGravityReduction);

        public float WaterJumpVelocity => LaunchVelocityFor(waterJumpHeight);
        public float HydroDashSpeed => hydroDashDistance / hydroDashDuration;
        public float SolarBurstVelocity => LaunchVelocityFor(solarBurstHeight);

        public float Acceleration => maxRunSpeed / accelerationTime;
        public float Deceleration => maxRunSpeed / decelerationTime;

        void OnValidate()
        {
            if (minJumpHeight > maxJumpHeight) minJumpHeight = maxJumpHeight;
        }
    }
}
