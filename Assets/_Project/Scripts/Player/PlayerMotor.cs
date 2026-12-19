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
            AirJumpLimit = tuning.maxAirJumps;
            _airJumpsLeft = AirJumpLimit;
        }

        // --- P3-01: kỹ năng mở khóa (PlayerAbilities bật / tắt). Mặc định mở hết để test và phòng thử cũ không đổi ---

        /// <summary>Số lần nhảy trên không được phép (0 khi chưa có Nhảy Kép Nở Hoa).</summary>
        public int AirJumpLimit { get; set; }
        /// <summary>Bám, leo, bật tường và trèo mép (Bám Tường Từ Tính, Vùng Kim).</summary>
        public bool WallClingEnabled { get; set; } = true;
        public bool DashEnabled { get; set; } = true;
        /// <summary>Đập Đất Địa Chấn: trên không giữ xuống + Dash.</summary>
        public bool SlamEnabled { get; set; } = true;
        /// <summary>Dựng Cột Hổ Phách: đứng trên đất giữ xuống + Dash.</summary>
        public bool PillarEnabled { get; set; } = true;
        /// <summary>Cột Hổ Phách hết hồi (TraversalAbilities đặt mỗi bước).</summary>
        public bool PillarReady { get; set; } = true;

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
        public bool CanDash => !IsDashing && !IsBashAiming && !IsSlamming && !IsGrappling && _dashCooldownTimer <= 0f && (Grounded || _airDashAvailable);

        /// <summary>Đang ngắm Tidal Bash: SON khựng lại giữa không trung.</summary>
        public bool IsBashAiming { get; private set; }
        public bool BashLaunchedThisStep { get; private set; }

        /// <summary>Đang lao thẳng xuống (Đập Đất Địa Chấn).</summary>
        public bool IsSlamming { get; private set; }
        /// <summary>Vừa đập xuống đất ở bước gần nhất.</summary>
        public bool SlamLandedThisStep { get; private set; }
        /// <summary>Vừa yêu cầu dựng Cột Hổ Phách (TraversalAbilities dựng cột rồi gọi <see cref="LaunchUp"/>).</summary>
        public bool PillarRequestedThisStep { get; private set; }

        /// <summary>Đang đu dây leo (Vine Grapple).</summary>
        public bool IsGrappling { get; private set; }
        public Vector2 GrappleAnchor { get; private set; }
        public float RopeLength { get; private set; }

        Vector2 _position;
        float _slamWindupTimer;
        float _ropeTarget;

        /// <summary>Đặt lại trạng thái (spawn, hồi sinh, dịch chuyển).</summary>
        public void Reset(Vector2 position, bool grounded)
        {
            _velocity = Vector2.zero;
            _position = position;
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
            _airJumpsLeft = AirJumpLimit;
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
            IsSlamming = false;
            SlamLandedThisStep = false;
            PillarRequestedThisStep = false;
            IsGrappling = false;
            _slamWindupTimer = 0f;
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
            SlamLandedThisStep = false;
            PillarRequestedThisStep = false;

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

            // --- Đập Đất Địa Chấn: khựng một nhịp rồi lao thẳng xuống, không trọng lực, không điều khiển ngang ---
            if (IsSlamming)
            {
                _jumpBufferTimer = 0f;
                _dashBufferTimer = 0f;
                GravityScale = 0f;
                FallTime = 0f;
                if (_slamWindupTimer > 0f)
                {
                    _slamWindupTimer -= dt;
                    _velocity = Vector2.zero;
                    return Vector2.zero;
                }
                _velocity = new Vector2(0f, -_tuning.slamSpeed);
                return _velocity * dt;
            }

            // --- Đu dây leo: con lắc quanh nụ hoa neo ---
            if (IsGrappling)
            {
                if (_jumpBufferTimer > 0f)
                {
                    // Nhảy khi đang đu: buông dây và bật lên, giữ đà ngang
                    ReleaseGrapple(1f);
                    _velocity.y = Mathf.Max(_velocity.y, _tuning.GrappleJumpVelocity);
                    BeginJump();
                }
                else
                {
                    return GrappleStep(move, moveY, dt);
                }
            }

            if (!controlLocked && !IsDashing && !IsWallClinging && Mathf.Abs(move) > 0.01f) Facing = move > 0f ? 1 : -1;

            // --- Thổ (P3-03): giữ xuống + Dash. Trên không: Đập Đất; trên đất: Dựng Cột Hổ Phách ---
            if (_dashBufferTimer > 0f && moveY < -0.5f && !IsDashing && !IsWallClinging)
            {
                if (!Grounded && SlamEnabled)
                {
                    StartSlam();
                    return Vector2.zero;
                }
                if (Grounded && PillarEnabled && PillarReady)
                {
                    _dashBufferTimer = 0f;
                    PillarRequestedThisStep = true;
                }
            }

            // --- Dash: theo phím hướng, không có thì theo hướng mặt; tường chắn ngay trước thì không dash ---
            if (_dashBufferTimer > 0f && CanDash && DashEnabled)
            {
                int dir = Mathf.Abs(move) > AxisThreshold ? (move > 0f ? 1 : -1) : Facing;
                if (WallSide != dir) StartDash(dir);
            }

            if (IsDashing)
            {
                bool wantsJump = _jumpBufferTimer > 0f &&
                                 (Grounded || _coyoteTimer > 0f || (WallSide != 0 && WallClingEnabled) || _airJumpsLeft > 0);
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
            IsWallClinging = WallClingEnabled && input.GrabHeld && WallSide != 0 && !controlLocked && (!Grounded || moveY > AxisThreshold);
            _clungPrevStep = IsWallClinging;
            if (IsWallClinging)
            {
                _lastWallSide = WallSide;
                _wallCoyoteTimer = _tuning.wallCoyoteTime;
                _airDashAvailable = true;
                _airJumpsLeft = AirJumpLimit;
                IsJumping = false;
                Facing = WallSide;
                _velocity.x = 0f;
                _velocity.y = moveY > AxisThreshold ? _tuning.climbUpSpeed
                            : moveY < -AxisThreshold ? -_tuning.climbDownSpeed
                            : 0f;
            }
            else if (WallClingEnabled && wasClinging && WallSide == 0 && input.GrabHeld && moveY > AxisThreshold && !Grounded)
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
            else if (_jumpBufferTimer > 0f && !Grounded && WallClingEnabled && (WallSide != 0 || _wallCoyoteTimer > 0f))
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

        void StartSlam()
        {
            IsSlamming = true;
            _slamWindupTimer = _tuning.slamWindup;
            _dashBufferTimer = 0f;
            _jumpBufferTimer = 0f;
            IsDashing = false;
            IsJumping = false;
            IsWallClinging = false;
            _clungPrevStep = false;
            _velocity = Vector2.zero;
            GravityScale = 0f;
            FallTime = 0f;
        }

        /// <summary>Cú Đập vừa phá sàn nứt: lao tiếp xuống tầng dưới (không khựng lại).</summary>
        public void ContinueSlam()
        {
            IsSlamming = true;
            _slamWindupTimer = 0f;
            Grounded = false;
            _velocity = new Vector2(0f, -_tuning.slamSpeed);
        }

        /// <summary>Bật thẳng lên với vận tốc <paramref name="velocityY"/> (Cột Hổ Phách nâng SON). Không bị cắt khi thả nhảy.</summary>
        public void LaunchUp(float velocityY)
        {
            _velocity.y = velocityY;
            Grounded = false;
            IsJumping = false;
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            FallTime = 0f;
        }

        // --- Vine Grapple (P3-02): VineGrapple quyết định khi nào móc / buông, motor lo con lắc ---

        /// <summary>Móc dây vào nụ hoa ở <paramref name="anchor"/>; dây dài <paramref name="ropeLength"/> tính từ tâm SON.</summary>
        public void BeginGrapple(Vector2 anchor, float ropeLength)
        {
            IsGrappling = true;
            GrappleAnchor = anchor;
            // dây bắt đầu đúng khoảng cách hiện tại rồi thu dần về độ dài muốn (giật SON vào quỹ đạo, không dịch chuyển tức thời)
            Vector2 center = _position + Vector2.up * (_tuning.colliderSize.y * 0.5f);
            RopeLength = Mathf.Clamp(Vector2.Distance(center, anchor), _tuning.grappleMinRope, _tuning.grappleRadius);
            _ropeTarget = Mathf.Clamp(ropeLength, _tuning.grappleMinRope, _tuning.grappleRadius);
            IsDashing = false;
            _dashTimer = 0f;
            IsJumping = false;
            IsWallClinging = false;
            _clungPrevStep = false;
            IsSlamming = false;
            FallTime = 0f;
            // Móc dây trả lại Dash và lượt nhảy trên không (spec §4.2)
            _airDashAvailable = true;
            _dashCooldownTimer = 0f;
            _airJumpsLeft = AirJumpLimit;
        }

        /// <summary>Buông dây, giữ đà con lắc (nhân <paramref name="boost"/>).</summary>
        public void ReleaseGrapple(float boost)
        {
            if (!IsGrappling) return;
            IsGrappling = false;
            _velocity *= boost;
            _controlLockTimer = Mathf.Max(_controlLockTimer, _tuning.grappleReleaseLock);
            _airDashAvailable = true;
            _airJumpsLeft = AirJumpLimit;
            FallTime = 0f;
        }

        Vector2 GrappleStep(float move, float moveY, float dt)
        {
            Vector2 center = _position + Vector2.up * (_tuning.colliderSize.y * 0.5f);
            Vector2 v = _velocity;
            v.y -= _tuning.Gravity * _tuning.grappleGravityScale * dt;
            v.x += move * _tuning.grappleSwingAcceleration * dt;
            v *= 1f - _tuning.grappleDamping * dt;

            // Lên / xuống: thu / thả dây
            if (moveY > AxisThreshold) _ropeTarget = Mathf.Max(_tuning.grappleMinRope, _ropeTarget - _tuning.grappleReelSpeed * dt);
            else if (moveY < -AxisThreshold) _ropeTarget = Mathf.Min(_tuning.grappleRadius, _ropeTarget + _tuning.grappleReelSpeed * dt);
            RopeLength = Mathf.MoveTowards(RopeLength, _ropeTarget, Mathf.Max(_tuning.grappleSnapSpeed, _tuning.grappleReelSpeed) * dt);

            // Dây căng: đưa về đúng vòng tròn và bỏ phần vận tốc kéo giãn dây (giữ phần tiếp tuyến: con lắc)
            Vector2 next = center + v * dt;
            Vector2 d = next - GrappleAnchor;
            float len = d.magnitude;
            if (len > RopeLength && len > 1e-4f)
            {
                Vector2 n = d / len;
                next = GrappleAnchor + n * RopeLength;
                float radial = Vector2.Dot(v, n);
                if (radial > 0f) v -= n * radial;
            }
            Vector2 delta = next - center;
            _velocity = Vector2.ClampMagnitude(v, _tuning.grappleMaxSpeed);
            if (Mathf.Abs(_velocity.x) > 0.5f) Facing = _velocity.x > 0f ? 1 : -1;
            GravityScale = _tuning.grappleGravityScale;
            FallTime = 0f;
            return delta;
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
            _airJumpsLeft = AirJumpLimit;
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
            IsSlamming = false;
            IsGrappling = false;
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
            _position = result.Position;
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
            if (Grounded && IsSlamming && _slamWindupTimer <= 0f)
            {
                IsSlamming = false;
                SlamLandedThisStep = true;
            }
            if (Grounded)
            {
                _velocity.y = 0f;
                IsJumping = false;
                IsWallClinging = false;
                FallTime = 0f;
                _airDashAvailable = true;
                _airJumpsLeft = AirJumpLimit;
                if (!wasGrounded && _tuning.landingResetsDashCooldown) _dashCooldownTimer = 0f;
            }
            if (WallSide == 0) IsWallClinging = false;
        }
    }
}
