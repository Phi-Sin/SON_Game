using SON.Core;
using UnityEngine;

namespace SON.Player
{
    /// <summary>Thứ có thể Bash vào: giọt sương lơ lửng, đạn năng lượng, quái đang choáng (spec §4.2).</summary>
    public interface IBashTarget
    {
        Vector2 Position { get; }
        bool CanBeBashed { get; }
        /// <summary>SON phóng theo <paramref name="launchDirection"/>; mục tiêu bị hất ngược lại.</summary>
        void OnBashed(Vector2 launchDirection);
        /// <summary>Sáng lên khi SON đang trong tầm Bash, để người chơi biết có thể Bash.</summary>
        void SetHighlighted(bool on);
    }

    /// <summary>Tìm mục tiêu Bash gần nhất (bản thật: <see cref="BashTarget"/>; test dùng bản giả).</summary>
    public interface IBashTargetQuery
    {
        bool TryFindNearest(Vector2 center, float radius, out IBashTarget target);
    }

    /// <summary>
    /// Tidal Bash (P1-08, chính thức từ P3-04, kiểu Ori Bash): ở gần mục tiêu (giọt sương, quái đang choáng,
    /// lõi Boss), nhấn và giữ nút Bash thì thời gian chậm 85%
    /// tối đa 1.2 s thực, chọn hướng 360° bằng cần/phím hướng, thả ra thì SON phóng đi và mục tiêu bị hất ngược.
    /// Không cấp phát bộ nhớ mỗi bước.
    /// </summary>
    public class TidalBash
    {
        const float AimDeadZone = 0.25f;

        readonly MovementTuningSO _tuning;
        readonly IBashTargetQuery _query;
        float _pressBuffer;
        float _aimTime;

        public TidalBash(MovementTuningSO tuning, IBashTargetQuery query)
        {
            _tuning = tuning;
            _query = query;
        }

        public bool Enabled { get; set; } = true;
        public bool IsAiming { get; private set; }
        public IBashTarget Target { get; private set; }
        /// <summary>Hướng phóng hiện tại (đã chuẩn hóa).</summary>
        public Vector2 AimDirection { get; private set; } = Vector2.up;
        /// <summary>Thời gian thực còn lại trước khi tự phóng.</summary>
        public float AimTimeRemaining => IsAiming ? Mathf.Max(0f, _tuning.bashMaxHoldTime - _aimTime) : 0f;
        public bool LaunchedThisStep { get; private set; }
        /// <summary>Mục tiêu gần nhất đang trong tầm (chưa ngắm), null nếu không có.</summary>
        public IBashTarget Candidate { get; private set; }

        /// <summary>
        /// Gọi mỗi bước FixedUpdate trước <see cref="PlayerMotor.Step"/>.
        /// <paramref name="realDt"/> là thời gian thực của bước (không bị slow-motion làm chậm).
        /// </summary>
        public void Tick(in MotorInput input, PlayerMotor motor, Vector2 center, float realDt)
        {
            LaunchedThisStep = false;

            if (!IsAiming)
            {
                if (input.BashPressed) _pressBuffer = _tuning.jumpBufferTime;
                else _pressBuffer -= realDt;

                IBashTarget target = null;
                if (Enabled && _query != null) _query.TryFindNearest(center, _tuning.bashRadius, out target);
                SetCandidate(target);

                if (target != null && _pressBuffer > 0f && input.BashHeld && !motor.IsBashAiming)
                    Begin(motor, center, target);
                return;
            }

            Vector2 stick = input.Move;
            if (stick.sqrMagnitude > AimDeadZone * AimDeadZone) AimDirection = stick.normalized;

            _aimTime += realDt;
            if (!input.BashHeld || _aimTime >= _tuning.bashMaxHoldTime) Launch(motor);
        }

        void SetCandidate(IBashTarget target)
        {
            if (ReferenceEquals(target, Candidate)) return;
            Candidate?.SetHighlighted(false);
            Candidate = target;
            Candidate?.SetHighlighted(true);
        }

        void Begin(PlayerMotor motor, Vector2 center, IBashTarget target)
        {
            IsAiming = true;
            Target = target;
            _aimTime = 0f;
            _pressBuffer = 0f;
            // Mặc định phóng ra xa mục tiêu, không có thì phóng lên
            Vector2 away = center - target.Position;
            AimDirection = away.sqrMagnitude > 0.01f ? away.normalized : Vector2.up;
            motor.BeginBashAim();
            TimeScaleService.SetSlowMotion(_tuning.bashTimeScale);
        }

        void Launch(PlayerMotor motor)
        {
            motor.LaunchBash(AimDirection);
            Target?.OnBashed(AimDirection);
            End();
            LaunchedThisStep = true;
            HitstopService.Light();
        }

        /// <summary>Thoát ngắm mà không phóng (dịch chuyển, bị đánh...).</summary>
        public void Cancel(PlayerMotor motor)
        {
            if (!IsAiming) return;
            motor?.CancelBashAim();
            End();
        }

        void End()
        {
            SetCandidate(null);
            IsAiming = false;
            Target = null;
            _aimTime = 0f;
            TimeScaleService.ClearSlowMotion();
        }
    }
}
