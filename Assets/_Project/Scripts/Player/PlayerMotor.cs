using UnityEngine;

namespace SON.Player
{
    /// <summary>
    /// Lõi di chuyển kiểu Ori (spec §4.1, §4.2), thuần C# và tất định để test được ở EditMode.
    /// Mỗi bước FixedUpdate: <see cref="Step"/> tính độ dời, thân nhân vật di chuyển,
    /// rồi <see cref="ApplyResult"/> nhận kết quả va chạm.
    /// Gồm chạy, nhảy biến thiên, bám/bật tường, Dash và phần vật lý của Tidal Bash.
    /// </summary>
    public class PlayerMotor
    {
        readonly MovementTuningSO _tuning;

        Vector2 _velocity;
        float _coyoteTimer;
        float _jumpBufferTimer;
        float _dashBufferTimer;
        float _jumpStartY;
        float _positionY;
        float _wallCoyoteTimer;
        int _lastWallSide;
        float _controlLockTimer;
        float _dashTimer;
        float _dashCooldownTimer;
        bool _airDashAvailable = true;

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
        /// <summary>Hệ số trọng lực đã dùng ở bước gần nhất (1, 1 − apex, fast fall, hoặc 0 khi dash/ngắm Bash).</summary>
        public float GravityScale { get; private set; } = 1f;
        /// <summary>Thời gian đã rơi nhanh (ngoài vùng đỉnh), dùng để tăng dần trọng lực.</summary>
        public float FallTime { get; private set; }
        /// <summary>1 = quay phải, −1 = quay trái.</summary>
        public int Facing { get; private set; } = 1;
        /// <summary>Vừa bật nhảy (từ đất hoặc từ tường) ở bước gần nhất.</summary>
        public bool JumpedThisStep { get; private set; }

        /// <summary>Tường sát bên: −1 trái, 1 phải, 0 không có.</summary>
        public int WallSide { get; private set; }
        public bool IsWallClinging { get; private set; }
        public bool WallJumpedThisStep { get; private set; }

        public bool IsDashing { get; private set; }
        public int DashDirection { get; private set; } = 1;
        public bool DashedThisStep { get; private set; }
        public float DashCooldownTimer => _dashCooldownTimer;
        /// <summary>Dash được không: hết hồi, và nếu đang trên không thì còn lượt dash trên không.</summary>
        public bool CanDash => !IsDashing && !IsBashAiming && _dashCooldownTimer <= 0f && (Grounded || _airDashAvailable);

        /// <summary>Đang ngắm Tidal Bash: SON khựng lại giữa không trung.</summary>
        public bool IsBashAiming { get; private set; }
        public bool BashLaunchedThisStep { get; private set; }

        /// <summary>Đặt lại trạng thái (spawn, hồi sinh, dịch chuyển).</summary>
        public void Reset(Vector2 position, bool grounded)
        {
            _velocity = Vector2.zero;
            _coyoteTimer = grounded ? _tuning.coyoteTime : 0f;
            _jumpBufferTimer = 0f;
            _dashBufferTimer = 0f;
            _positionY = position.y;
            _wallCoyoteTimer = 0f;
            _lastWallSide = 0;
            _controlLockTimer = 0f;
            _dashTimer = 0f;
            _dashCooldownTimer = 0f;
            _airDashAvailable = true;
            Grounded = grounded;
            IsJumping = false;
            JumpedThisStep = false;
            WallJumpedThisStep = false;
            DashedThisStep = false;
            BashLaunchedThisStep = false;
            IsDashing = false;
            IsWallClinging = false;
            IsBashAiming = false;
            WallSide = 0;
            GravityScale = 1f;
            FallTime = 0f;
        }

        /// <summary>Tính độ dời cho một bước vật lý dài <paramref name="dt"/> giây.</summary>
        public Vector2 Step(in MotorInput input, float dt)
        {
            JumpedThisStep = false;
            WallJumpedThisStep = false;
            DashedThisStep = false;
            BashLaunchedThisStep = false;

            // Ngắm Bash: đứng yên, chờ TidalBash cho phóng
            if (IsBashAiming)
            {
                _velocity = Vector2.zero;
                GravityScale = 0f;
                return Vector2.zero;
            }

            // --- Bộ đếm ---
            if (Grounded && !IsJumping) _coyoteTimer = _tuning.coyoteTime;
            else _coyoteTimer -= dt;

            if (input.JumpPressed) _jumpBufferTimer = _tuning.jumpBufferTime;
            else _jumpBufferTimer -= dt;

            // Spec §4.1: dash cũng được buffer như nhảy
            if (input.DashPressed) _dashBufferTimer = _tuning.jumpBufferTime;
            else _dashBufferTimer -= dt;

            _dashCooldownTimer -= dt;
            _controlLockTimer -= dt;
            _wallCoyoteTimer -= dt;

            float move = Mathf.Clamp(input.MoveX, -1f, 1f);
            bool controlLocked = _controlLockTimer > 0f;
            if (!controlLocked && !IsDashing && Mathf.Abs(move) > 0.01f) Facing = move > 0f ? 1 : -1;

            // --- Dash ---
            if (_dashBufferTimer > 0f && CanDash) StartDash(move);

            if (IsDashing)
            {
                bool canGroundJump = Grounded || _coyoteTimer > 0f;
                if (_jumpBufferTimer > 0f && canGroundJump)
                {
                    EndDash(); // nhảy cắt ngang dash, giữ hướng với tốc độ chạy tối đa
                }
                else
                {
                    // Bước cuối chỉ đi phần thời gian còn lại để quãng dash đúng dashDistance
                    float stepTime = Mathf.Min(dt, _dashTimer);
                    _dashTimer -= dt;
                    float speed = DashDirection * _tuning.DashSpeed;
                    _velocity = new Vector2(speed, 0f);
                    GravityScale = 0f;
                    FallTime = 0f;
                    if (_dashTimer <= 1e-5f) EndDash();
                    return new Vector2(speed * stepTime, 0f);
                }
            }

            // --- Chạy ngang (khóa ngắn sau bật tường / Bash để giữ quán tính) ---
            if (!controlLocked)
            {
                float target = move * _tuning.maxRunSpeed;
                bool accelerating = Mathf.Abs(target) > 0.01f &&
                                    (Mathf.Abs(_velocity.x) < 0.01f || Mathf.Sign(target) == Mathf.Sign(_velocity.x)) &&
                                    Mathf.Abs(target) >= Mathf.Abs(_velocity.x);
                float rate = accelerating ? _tuning.Acceleration : _tuning.Deceleration;
                if (!Grounded) rate *= _tuning.airControl;
                _velocity.x = Mathf.MoveTowards(_velocity.x, target, rate * dt);
            }

            // --- Bám tường: trên không, đang rơi, ấn vào tường; đã bám thì giữ chặt tới khi ấn ra ---
            if (Grounded || WallSide == 0 || IsJumping)
            {
                IsWallClinging = false;
            }
            else if (_velocity.y <= 0f)
            {
                bool pressingInto = move * WallSide > 0.3f;
                bool pressingAway = move * WallSide < -0.3f;
                if (pressingAway) IsWallClinging = false;
                else if (!controlLocked && (pressingInto || IsWallClinging)) IsWallClinging = true;
            }
            if (IsWallClinging)
            {
                _wallCoyoteTimer = _tuning.wallCoyoteTime;
                _lastWallSide = WallSide;
                _airDashAvailable = true;
                _velocity.x = 0f;
                Facing = -WallSide; // quay mặt ra ngoài, sẵn sàng bật
            }

            // --- Bật nhảy: ưu tiên từ đất (buffer + coyote), sau đó bật tường ---
            bool canJump = Grounded || _coyoteTimer > 0f;
            if (_jumpBufferTimer > 0f && canJump && !IsJumping)
            {
                _velocity.y = _tuning.JumpVelocity;
                BeginJump();
            }
            else if (_jumpBufferTimer > 0f && !Grounded && (WallSide != 0 || _wallCoyoteTimer > 0f))
            {
                int side = WallSide != 0 ? WallSide : _lastWallSide;
                _velocity.x = -side * _tuning.wallJumpHorizontalSpeed;
                _velocity.y = _tuning.WallJumpVelocity;
                _controlLockTimer = _tuning.wallJumpControlLock;
                _wallCoyoteTimer = 0f;
                Facing = -side;
                IsWallClinging = false;
                BeginJump();
                WallJumpedThisStep = true;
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

            // --- Trọng lực: apex hang, fast fall tăng dần, trượt tường ---
            float scale = 1f;
            float maxFall = IsWallClinging ? _tuning.wallSlideSpeed : _tuning.maxFallSpeed;
            if (!Grounded)
            {
                if (Mathf.Abs(_velocity.y) < _tuning.apexVelocityThreshold)
                {
                    scale = 1f - _tuning.apexGravityReduction;
                }
                else if (_velocity.y < 0f && !IsWallClinging)
                {
                    // Rơi càng lâu (càng cao) trọng lực càng tăng, tới mức trần
                    float ramp = Mathf.Clamp01(FallTime / _tuning.fallGravityRampTime);
                    scale = Mathf.Lerp(_tuning.fastFallMultiplier, _tuning.maxFallGravityMultiplier, ramp);
                    FallTime += dt;
                }
            }
            if (Grounded || IsWallClinging || _velocity.y >= 0f) FallTime = 0f;
            GravityScale = scale;
            float g = _tuning.Gravity * scale;

            // Tích phân chính xác cho gia tốc không đổi trong bước: Δy = v·dt − ½·g·dt²
            float dy = _velocity.y * dt - 0.5f * g * dt * dt;
            _velocity.y -= g * dt;
            if (_velocity.y < -maxFall)
            {
                _velocity.y = -maxFall;
                dy = Mathf.Max(dy, -maxFall * dt);
            }
            if (IsJumping && _velocity.y <= 0f) IsJumping = false;

            return new Vector2(_velocity.x * dt, dy);
        }

        void BeginJump()
        {
            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;
            _jumpStartY = _positionY;
            IsJumping = true;
            Grounded = false;
            JumpedThisStep = true;
            FallTime = 0f;
        }

        void StartDash(float move)
        {
            int dir = IsWallClinging ? -WallSide : (Mathf.Abs(move) > 0.3f ? (move > 0f ? 1 : -1) : Facing);
            DashDirection = dir;
            Facing = dir;
            IsDashing = true;
            IsJumping = false;
            IsWallClinging = false;
            _dashTimer = _tuning.dashDuration;
            _dashCooldownTimer = _tuning.dashCooldown;
            _dashBufferTimer = 0f;
            if (!Grounded) _airDashAvailable = false;
            DashedThisStep = true;
        }

        void EndDash()
        {
            IsDashing = false;
            _dashTimer = 0f;
            _velocity.x = DashDirection * _tuning.maxRunSpeed;
        }

        // --- Tidal Bash (P1-08): TidalBash quyết định khi nào ngắm/phóng, motor lo phần vật lý ---

        /// <summary>Bắt đầu ngắm: SON khựng lại giữa không trung.</summary>
        public void BeginBashAim()
        {
            IsBashAiming = true;
            IsDashing = false;
            IsJumping = false;
            IsWallClinging = false;
            _velocity = Vector2.zero;
            FallTime = 0f;
        }

        /// <summary>Phóng theo hướng đã chọn; hồi Dash ngay (spec §4.2).</summary>
        public void LaunchBash(Vector2 direction)
        {
            IsBashAiming = false;
            Vector2 dir = direction.sqrMagnitude > 1e-6f ? direction.normalized : Vector2.up;
            _velocity = dir * _tuning.bashLaunchSpeed;
            if (Mathf.Abs(dir.x) > 0.01f) Facing = dir.x > 0f ? 1 : -1;
            _controlLockTimer = _tuning.bashControlLock;
            _dashCooldownTimer = 0f;
            _airDashAvailable = true;
            _coyoteTimer = 0f;
            Grounded = false;
            FallTime = 0f;
            BashLaunchedThisStep = true;
        }

        /// <summary>Hủy ngắm mà không phóng.</summary>
        public void CancelBashAim() => IsBashAiming = false;

        /// <summary>Nhận kết quả va chạm sau khi thân nhân vật đã di chuyển.</summary>
        public void ApplyResult(in MoveResult result)
        {
            _positionY = result.Position.y;
            WallSide = result.WallContact;

            if (result.HitCeiling && _velocity.y > 0f)
            {
                _velocity.y = 0f;
                IsJumping = false;
            }
            if ((result.HitWallLeft && _velocity.x < 0f) || (result.HitWallRight && _velocity.x > 0f))
                _velocity.x = 0f;

            bool wasGrounded = Grounded;
            Grounded = result.Grounded && _velocity.y <= 0f;
            if (Grounded)
            {
                _velocity.y = 0f;
                IsJumping = false;
                IsWallClinging = false;
                FallTime = 0f;
                if (!wasGrounded)
                {
                    // Chạm đất: hồi dash ngay (spec §4.2)
                    _dashCooldownTimer = 0f;
                    _airDashAvailable = true;
                }
            }
            if (WallSide == 0) IsWallClinging = false;
        }
    }
}
