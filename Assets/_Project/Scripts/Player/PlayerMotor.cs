using UnityEngine;

namespace SON.Player
{
    /// <summary>
    /// Lõi di chuyển kiểu Ori (spec §4.1, §4.2), thuần C# và tất định để test được ở EditMode.
    /// Mỗi bước FixedUpdate: <see cref="Step"/> tính độ dời, thân nhân vật di chuyển,
    /// rồi <see cref="ApplyResult"/> nhận kết quả va chạm.
    /// Gồm chạy, nhảy biến thiên, nhảy trên không, bám/leo/bật tường, Dash và phần vật lý của Tidal Bash.
    /// </summary>
    public class PlayerMotor
    {
        const float AxisThreshold = 0.3f;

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
        int _airJumpsLeft;
        bool _clungPrevStep;

        public PlayerMotor(MovementTuningSO tuning)
        {
            _tuning = tuning;
            _airJumpsLeft = tuning.maxAirJumps;
        }

        public MovementTuningSO Tuning => _tuning;
        public Vector2 Velocity => _velocity;
        public bool Grounded { get; private set; }
        /// <summary>Đang trong pha đi lên của một cú nhảy do người chơi bấm.</summary>
        public bool IsJumping { get; private set; }
        public float CoyoteTimer => _coyoteTimer;
        public float JumpBufferTimer => _jumpBufferTimer;
        /// <summary>Hệ số trọng lực đã dùng ở bước gần nhất (1, 1 − apex, fast fall, hoặc 0 khi dash/bám/ngắm Bash).</summary>
        public float GravityScale { get; private set; } = 1f;
        /// <summary>Thời gian đã rơi nhanh (ngoài vùng đỉnh), dùng để tăng dần trọng lực.</summary>
        public float FallTime { get; private set; }
        /// <summary>1 = quay phải, −1 = quay trái.</summary>
        public int Facing { get; private set; } = 1;
        /// <summary>Vừa bật nhảy (từ đất, từ tường hoặc trên không) ở bước gần nhất.</summary>
        public bool JumpedThisStep { get; private set; }
        public bool AirJumpedThisStep { get; private set; }
        /// <summary>Số lần nhảy trên không còn lại.</summary>
        public int AirJumpsLeft => _airJumpsLeft;

        /// <summary>Tường sát bên: −1 trái, 1 phải, 0 không có.</summary>
        public int WallSide { get; private set; }
        /// <summary>Đang bám tường (giữ Ctrl): không trọng lực, lên/xuống để leo.</summary>
        public bool IsWallClinging { get; private set; }
        public bool WallJumpedThisStep { get; private set; }
        /// <summary>Vừa trèo qua mép trên của tường.</summary>
        public bool MantledThisStep { get; private set; }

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
            _airJumpsLeft = _tuning.maxAirJumps;
            Grounded = grounded;
            _clungPrevStep = false;
            IsJumping = false;
            JumpedThisStep = false;
            AirJumpedThisStep = false;
            WallJumpedThisStep = false;
            MantledThisStep = false;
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
            AirJumpedThisStep = false;
            WallJumpedThisStep = false;
            MantledThisStep = false;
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
            float moveY = Mathf.Clamp(input.MoveY, -1f, 1f);
            bool controlLocked = _controlLockTimer > 0f;
            if (!controlLocked && !IsDashing && !IsWallClinging && Mathf.Abs(move) > 0.01f) Facing = move > 0f ? 1 : -1;

            // --- Dash: theo phím hướng, không có thì theo hướng mặt; tường chắn ngay trước thì không dash ---
            if (_dashBufferTimer > 0f && CanDash)
            {
                int dir = Mathf.Abs(move) > AxisThreshold ? (move > 0f ? 1 : -1) : Facing;
                if (WallSide != dir) StartDash(dir);
            }

            if (IsDashing)
            {
                bool wantsJump = _jumpBufferTimer > 0f &&
                                 (Grounded || _coyoteTimer > 0f || WallSide != 0 || _airJumpsLeft > 0);
                if (wantsJump)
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

            // --- Bám & leo tường: giữ Ctrl khi sát tường (trên đất thì cần ấn lên) ---
            bool wasClinging = _clungPrevStep;
            IsWallClinging = input.GrabHeld && WallSide != 0 && !controlLocked && (!Grounded || moveY > AxisThreshold);
            _clungPrevStep = IsWallClinging;
            if (IsWallClinging)
            {
                _lastWallSide = WallSide;
                _wallCoyoteTimer = _tuning.wallCoyoteTime;
                _airDashAvailable = true;
                _airJumpsLeft = _tuning.maxAirJumps;
                IsJumping = false;
                Facing = WallSide;
                _velocity.x = 0f;
                _velocity.y = moveY > AxisThreshold ? _tuning.climbUpSpeed
                            : moveY < -AxisThreshold ? -_tuning.climbDownSpeed
                            : 0f;
            }
            else if (wasClinging && WallSide == 0 && input.GrabHeld && moveY > AxisThreshold && !Grounded)
            {
                // Leo hết tường: bật nhẹ lên và nhích vào trong để trèo qua mép
                _velocity.y = _tuning.MantleVelocity;
                _velocity.x = _lastWallSide * _tuning.maxRunSpeed;
                _controlLockTimer = _tuning.wallJumpControlLock;
                controlLocked = true;
                Facing = _lastWallSide;
                MantledThisStep = true;
            }
            else if (!controlLocked)
            {
                // --- Chạy ngang (khóa ngắn sau bật tường / Bash để giữ quán tính) ---
                float target = move * _tuning.maxRunSpeed;
                bool accelerating = Mathf.Abs(target) > 0.01f &&
                                    (Mathf.Abs(_velocity.x) < 0.01f || Mathf.Sign(target) == Mathf.Sign(_velocity.x)) &&
                                    Mathf.Abs(target) >= Mathf.Abs(_velocity.x);
                float rate = accelerating ? _tuning.Acceleration : _tuning.Deceleration;
                if (!Grounded) rate *= _tuning.airControl;
                _velocity.x = Mathf.MoveTowards(_velocity.x, target, rate * dt);
            }

            // --- Bật nhảy: từ đất (buffer + coyote) → bật tường → nhảy trên không ---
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
                _clungPrevStep = false;
                BeginJump();
                WallJumpedThisStep = true;
            }
            else if (_jumpBufferTimer > 0f && !Grounded && _airJumpsLeft > 0)
            {
                _airJumpsLeft--;
                _velocity.y = _tuning.AirJumpVelocity;
                BeginJump();
                AirJumpedThisStep = true;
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

            // Đang bám tường: không trọng lực, đi theo tốc độ leo
            if (IsWallClinging)
            {
                GravityScale = 0f;
                FallTime = 0f;
                return new Vector2(0f, _velocity.y * dt);
            }

            // --- Trọng lực: apex hang, fast fall tăng dần ---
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
            _velocity.y -= g * dt;
            if (_velocity.y < -_tuning.maxFallSpeed)
            {
                _velocity.y = -_tuning.maxFallSpeed;
                dy = Mathf.Max(dy, -_tuning.maxFallSpeed * dt);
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

        void StartDash(int dir)
        {
            _clungPrevStep = false;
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

        /// <summary>
        /// Lướt do kỹ năng (Liên Trảm Bạc): bỏ qua hồi chiêu dash và lượt dash trên không, vì kỹ năng đã tốn Spirit.
        /// </summary>
        public bool ForceDash(int dir)
        {
            if (IsBashAiming || IsDashing) return false;
            StartDash(dir);
            return true;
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
            _clungPrevStep = false;
            _velocity = Vector2.zero;
            FallTime = 0f;
        }

        /// <summary>Phóng theo hướng đã chọn; hồi Dash và lượt nhảy trên không ngay (spec §4.2).</summary>
        public void LaunchBash(Vector2 direction)
        {
            IsBashAiming = false;
            Vector2 dir = direction.sqrMagnitude > 1e-6f ? direction.normalized : Vector2.up;
            _velocity = dir * _tuning.bashLaunchSpeed;
            if (Mathf.Abs(dir.x) > 0.01f) Facing = dir.x > 0f ? 1 : -1;
            _controlLockTimer = _tuning.bashControlLock;
            _dashCooldownTimer = 0f;
            _airDashAvailable = true;
            _airJumpsLeft = _tuning.maxAirJumps;
            _coyoteTimer = 0f;
            Grounded = false;
            FallTime = 0f;
            BashLaunchedThisStep = true;
        }

        /// <summary>
        /// Trúng đòn (P2-12): hất SON theo <paramref name="velocity"/>, cắt dash / bám tường / ngắm Bash,
        /// khóa điều khiển ngang <paramref name="controlLock"/> giây để quán tính đẩy lùi không bị phím chạy xóa.
        /// </summary>
        public void ApplyKnockback(Vector2 velocity, float controlLock)
        {
            IsDashing = false;
            _dashTimer = 0f;
            IsBashAiming = false;
            IsWallClinging = false;
            _clungPrevStep = false;
            IsJumping = false;
            _velocity = velocity;
            if (velocity.y > 0f) Grounded = false;
            FallTime = 0f;
            _controlLockTimer = Mathf.Max(_controlLockTimer, controlLock);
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
                _airDashAvailable = true;
                _airJumpsLeft = _tuning.maxAirJumps;
                if (!wasGrounded && _tuning.landingResetsDashCooldown) _dashCooldownTimer = 0f;
            }
            if (WallSide == 0) IsWallClinging = false;
        }
    }
}
