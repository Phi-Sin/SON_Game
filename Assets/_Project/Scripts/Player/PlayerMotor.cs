using UnityEngine;

namespace SON.Player
{
    /// <summary>
    /// Lõi di chuyển kiểu Ori (spec §4.1), thuần C# và tất định để test được ở EditMode.
    /// Mỗi bước FixedUpdate: <see cref="Step"/> tính độ dời, thân nhân vật di chuyển,
    /// rồi <see cref="ApplyResult"/> nhận kết quả va chạm.
    /// </summary>
    public class PlayerMotor
    {
        readonly MovementTuningSO _tuning;

        Vector2 _velocity;
        float _coyoteTimer;
        float _jumpBufferTimer;
        float _jumpStartY;
        float _positionY;

        public PlayerMotor(MovementTuningSO tuning)
        {
            _tuning = tuning;
        }

        public MovementTuningSO Tuning => _tuning;
        public Vector2 Velocity => _velocity;
        public bool Grounded { get; private set; }
        /// <summary>Đang trong pha đi lên của một cú nhảy do người chơi bấm.</summary>
        public bool IsJumping { get; private set; }
        public float CoyoteTimer => _coyoteTimer;
        public float JumpBufferTimer => _jumpBufferTimer;
        /// <summary>Hệ số trọng lực đã dùng ở bước gần nhất (1, 1 − apex, hoặc fast fall).</summary>
        public float GravityScale { get; private set; } = 1f;
        /// <summary>Thời gian đã rơi nhanh (ngoài vùng đỉnh), dùng để tăng dần trọng lực.</summary>
        public float FallTime { get; private set; }
        /// <summary>1 = quay phải, −1 = quay trái.</summary>
        public int Facing { get; private set; } = 1;
        /// <summary>Vừa bật nhảy ở bước gần nhất.</summary>
        public bool JumpedThisStep { get; private set; }

        /// <summary>Đặt lại trạng thái (spawn, hồi sinh, dịch chuyển).</summary>
        public void Reset(Vector2 position, bool grounded)
        {
            _velocity = Vector2.zero;
            _coyoteTimer = grounded ? _tuning.coyoteTime : 0f;
            _jumpBufferTimer = 0f;
            _positionY = position.y;
            Grounded = grounded;
            IsJumping = false;
            JumpedThisStep = false;
            GravityScale = 1f;
            FallTime = 0f;
        }

        /// <summary>Tính độ dời cho một bước vật lý dài <paramref name="dt"/> giây.</summary>
        public Vector2 Step(in MotorInput input, float dt)
        {
            JumpedThisStep = false;

            // --- Bộ đếm coyote & buffer ---
            if (Grounded && !IsJumping) _coyoteTimer = _tuning.coyoteTime;
            else _coyoteTimer -= dt;

            if (input.JumpPressed) _jumpBufferTimer = _tuning.jumpBufferTime;
            else _jumpBufferTimer -= dt;

            // --- Chạy ngang ---
            float move = Mathf.Clamp(input.MoveX, -1f, 1f);
            if (Mathf.Abs(move) > 0.01f) Facing = move > 0f ? 1 : -1;
            float target = move * _tuning.maxRunSpeed;
            bool accelerating = Mathf.Abs(target) > 0.01f &&
                                (Mathf.Abs(_velocity.x) < 0.01f || Mathf.Sign(target) == Mathf.Sign(_velocity.x)) &&
                                Mathf.Abs(target) >= Mathf.Abs(_velocity.x);
            float rate = accelerating ? _tuning.Acceleration : _tuning.Deceleration;
            if (!Grounded) rate *= _tuning.airControl;
            _velocity.x = Mathf.MoveTowards(_velocity.x, target, rate * dt);

            // --- Bật nhảy (buffer + coyote) ---
            bool canJump = Grounded || _coyoteTimer > 0f;
            if (_jumpBufferTimer > 0f && canJump && !IsJumping)
            {
                _velocity.y = _tuning.JumpVelocity;
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                _jumpStartY = _positionY;
                IsJumping = true;
                Grounded = false;
                JumpedThisStep = true;
            }

            // --- Nhảy biến thiên: thả phím sớm thì cắt vận tốc đi lên ---
            if (IsJumping && !input.JumpHeld && _velocity.y > 0f)
            {
                float remaining = _tuning.minJumpHeight - (_positionY - _jumpStartY);
                float cut = remaining > 0f
                    ? JumpMath.LaunchVelocity(remaining, _tuning.Gravity, _tuning.apexVelocityThreshold, _tuning.apexGravityReduction)
                    : _tuning.apexVelocityThreshold;
                if (_velocity.y > cut) _velocity.y = cut;
            }

            // --- Trọng lực: apex hang & fast fall ---
            float scale = 1f;
            if (!Grounded)
            {
                if (Mathf.Abs(_velocity.y) < _tuning.apexVelocityThreshold)
                {
                    scale = 1f - _tuning.apexGravityReduction;
                }
                else if (_velocity.y < 0f)
                {
                    // Rơi càng lâu (càng cao) trọng lực càng tăng, tới mức trần
                    float ramp = Mathf.Clamp01(FallTime / _tuning.fallGravityRampTime);
                    scale = Mathf.Lerp(_tuning.fastFallMultiplier, _tuning.maxFallGravityMultiplier, ramp);
                    FallTime += dt;
                }
            }
            if (Grounded || _velocity.y >= 0f) FallTime = 0f;
            GravityScale = scale;
            float g = _tuning.Gravity * scale;

            // Tích phân chính xác cho gia tốc không đổi trong bước: Δy = v·dt − ½·g·dt²
            float dy = _velocity.y * dt - 0.5f * g * dt * dt;
            _velocity.y = Mathf.Max(_velocity.y - g * dt, -_tuning.maxFallSpeed);
            if (IsJumping && _velocity.y <= 0f) IsJumping = false;

            return new Vector2(_velocity.x * dt, dy);
        }

        /// <summary>Nhận kết quả va chạm sau khi thân nhân vật đã di chuyển.</summary>
        public void ApplyResult(in MoveResult result)
        {
            _positionY = result.Position.y;

            if (result.HitCeiling && _velocity.y > 0f)
            {
                _velocity.y = 0f;
                IsJumping = false;
            }
            if ((result.HitWallLeft && _velocity.x < 0f) || (result.HitWallRight && _velocity.x > 0f))
                _velocity.x = 0f;

            Grounded = result.Grounded && _velocity.y <= 0f;
            if (Grounded)
            {
                _velocity.y = 0f;
                IsJumping = false;
                FallTime = 0f;
            }
        }
    }
}
