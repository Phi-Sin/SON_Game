using NUnit.Framework;
using SON.Core;
using SON.Player;
using UnityEngine;

namespace SON.Tests
{
    /// <summary>Thân giả lập: nền y = 0 (tắt được) và hai tường đứng giới hạn vị trí chân theo trục X.</summary>
    class WalledBody : IMotorBody
    {
        public Vector2 Position { get; private set; }
        public bool HasFloor = true;
        /// <summary>Chân SON không vượt quá các mốc này (đã trừ nửa bề ngang).</summary>
        public float LeftLimit = float.NegativeInfinity;
        public float RightLimit = float.PositiveInfinity;

        public WalledBody(Vector2 start) { Position = start; }

        public MoveResult Move(Vector2 delta)
        {
            var r = new MoveResult();
            Vector2 p = Position + delta;
            if (p.x >= RightLimit) { p.x = RightLimit; r.HitWallRight = delta.x > 0f; }
            if (p.x <= LeftLimit) { p.x = LeftLimit; r.HitWallLeft = delta.x < 0f; }
            if (HasFloor && Position.y >= -0.001f && p.y <= 0f) { p.y = 0f; r.Grounded = true; }
            r.WallContact = p.x >= RightLimit - 0.001f ? 1 : p.x <= LeftLimit + 0.001f ? -1 : 0;
            r.Position = p;
            Position = p;
            return r;
        }
    }

    class FakeBashTarget : IBashTarget
    {
        public Vector2 Position { get; set; }
        public bool CanBeBashed => true;
        public int BashCount;
        public Vector2 LastDirection;
        public void OnBashed(Vector2 launchDirection) { BashCount++; LastDirection = launchDirection; }
    }

    class FakeBashQuery : IBashTargetQuery
    {
        public FakeBashTarget Target;
        public bool TryFindNearest(Vector2 center, float radius, out IBashTarget target)
        {
            target = Target != null && (Target.Position - center).magnitude <= radius ? Target : null;
            return target != null;
        }
    }

    public class TraversalTests
    {
        const float Dt = 1f / 60f;

        MovementTuningSO _tuning;
        PlayerMotor _motor;
        WalledBody _body;
        TidalBash _bash;
        FakeBashQuery _query;

        [SetUp]
        public void SetUp()
        {
            TimeScaleService.Reset();
            _tuning = ScriptableObject.CreateInstance<MovementTuningSO>();
            _motor = new PlayerMotor(_tuning);
            _query = new FakeBashQuery();
            _bash = new TidalBash(_tuning, _query);
            Place(Vector2.zero, grounded: true);
        }

        [TearDown]
        public void TearDown()
        {
            TimeScaleService.Reset();
            Object.DestroyImmediate(_tuning);
        }

        void Place(Vector2 p, bool grounded, bool floor = true, float right = float.PositiveInfinity)
        {
            _body = new WalledBody(p) { HasFloor = floor, RightLimit = right };
            _motor.Reset(p, grounded);
        }

        void Tick(MotorInput input)
        {
            Vector2 center = _body.Position + Vector2.up * 1.6f;
            _bash.Tick(input, _motor, center, Dt);
            Vector2 delta = _motor.Step(input, Dt);
            _motor.ApplyResult(_body.Move(delta));
        }

        void Tick(MotorInput input, int steps)
        {
            for (int i = 0; i < steps; i++) Tick(input);
        }

        static MotorInput Right => new MotorInput { MoveX = 1f };
        static MotorInput Dash => new MotorInput { DashPressed = true };

        /// <summary>Đặt SON trên không, sát tường phải, rồi ấn vào tường cho tới khi bám.</summary>
        void ClingToRightWall()
        {
            Place(new Vector2(0f, 20f), grounded: false, floor: false, right: 0f);
            Tick(Right); // lần đầu: nhận biết tường
            Tick(Right, 5);
            Assert.That(_motor.IsWallClinging, Is.True, "SON phải bám tường");
        }

        // --- P1-07: bám tường ---

        [Test]
        public void WallCling_SlidesAtWallSlideSpeed()
        {
            ClingToRightWall();
            Tick(Right, 30);
            Assert.That(_motor.Velocity.y, Is.EqualTo(-_tuning.wallSlideSpeed).Within(1e-3f));
            Assert.That(PlayerStateMachine.Evaluate(PlayerStateContext.From(_motor, 1f)), Is.EqualTo(PlayerState.WallCling));
        }

        [Test]
        public void WallCling_HoldsWithoutInputUntilPressingAway()
        {
            ClingToRightWall();
            Tick(MotorInput.None, 10);
            Assert.That(_motor.IsWallClinging, Is.True, "bám chặt khi thả phím");
            Tick(new MotorInput { MoveX = -1f });
            Assert.That(_motor.IsWallClinging, Is.False, "ấn ra ngoài thì rời tường");
        }

        [Test]
        public void WallCling_NotOnGround()
        {
            Place(Vector2.zero, grounded: true, right: 0f);
            Tick(Right, 10);
            Assert.That(_motor.WallSide, Is.EqualTo(1));
            Assert.That(_motor.IsWallClinging, Is.False);
        }

        // --- P1-07: bật tường ---

        [Test]
        public void WallJump_PushesAwayAndUp()
        {
            ClingToRightWall();
            Tick(new MotorInput { MoveX = 1f, JumpPressed = true, JumpHeld = true });
            Assert.That(_motor.WallJumpedThisStep, Is.True);
            Assert.That(_motor.Velocity.x, Is.EqualTo(-_tuning.wallJumpHorizontalSpeed).Within(1e-3f));
            Assert.That(_motor.Velocity.y, Is.GreaterThan(0f));
            Assert.That(_motor.Facing, Is.EqualTo(-1));
        }

        [Test]
        public void WallJump_HeldReachesWallJumpHeight()
        {
            ClingToRightWall();
            float startY = _body.Position.y;
            float peak = startY;
            Tick(new MotorInput { JumpPressed = true, JumpHeld = true });
            for (int i = 0; i < 120 && _motor.Velocity.y > -0.01f; i++)
            {
                Tick(new MotorInput { JumpHeld = true });
                peak = Mathf.Max(peak, _body.Position.y);
            }
            Assert.That(peak - startY, Is.EqualTo(_tuning.wallJumpHeight).Within(0.06f));
        }

        [Test]
        public void WallJump_CanClimbASingleWall()
        {
            ClingToRightWall();
            float startY = _body.Position.y;
            for (int i = 0; i < 300; i++)
            {
                bool jump = _motor.IsWallClinging;
                Tick(new MotorInput { MoveX = 1f, JumpPressed = jump, JumpHeld = true });
            }
            Assert.That(_body.Position.y - startY, Is.GreaterThan(6f), "bật tường liên tiếp phải leo lên được (kiểu Ori)");
        }

        [Test]
        public void WallJump_CoyoteAfterLeavingWall()
        {
            ClingToRightWall();
            Tick(new MotorInput { MoveX = -1f }, 3); // rời tường 50 ms
            Assert.That(_motor.WallSide, Is.EqualTo(0));
            Tick(new MotorInput { JumpPressed = true, JumpHeld = true });
            Assert.That(_motor.WallJumpedThisStep, Is.True);
        }

        // --- P1-07: Dash ---

        [Test]
        public void Dash_TravelsDashDistanceWithoutGravity()
        {
            Place(new Vector2(0f, 10f), grounded: false, floor: false);
            Tick(Dash);
            Assert.That(_motor.IsDashing, Is.True);
            int guard = 0;
            while (_motor.IsDashing && guard++ < 60) Tick(MotorInput.None);
            Assert.That(_body.Position.x, Is.EqualTo(_tuning.dashDistance).Within(0.01f));
            Assert.That(_body.Position.y, Is.EqualTo(10f).Within(1e-4f), "dash bay ngang, không rơi");
            Assert.That(_motor.Velocity.x, Is.EqualTo(_tuning.maxRunSpeed).Within(1e-3f), "ra khỏi dash giữ tốc độ chạy");
        }

        [Test]
        public void Dash_UsesInputDirectionOverFacing()
        {
            Tick(new MotorInput { MoveX = -1f, DashPressed = true });
            Assert.That(_motor.DashDirection, Is.EqualTo(-1));
        }

        [Test]
        public void Dash_CooldownIsHalfSecondOnGround()
        {
            Tick(Dash);
            Tick(MotorInput.None, 17); // 0.3 s
            Tick(Dash);
            Assert.That(_motor.IsDashing, Is.False, "chưa hồi xong 0.5 s");
            Tick(MotorInput.None, 6); // dash vẫn được buffer 120 ms, tới 0.5 s thì tự dash
            Assert.That(_motor.DashedThisStep || _motor.IsDashing, Is.False);
            Tick(MotorInput.None, 15);
            Tick(Dash);
            Assert.That(_motor.IsDashing, Is.True);
        }

        [Test]
        public void Dash_IsBufferedJustBeforeCooldownEnds()
        {
            Tick(Dash);
            Tick(MotorInput.None, 25); // ~0.43 s
            Tick(Dash);
            Assert.That(_motor.IsDashing, Is.False);
            int guard = 0;
            while (!_motor.IsDashing && guard++ < 10) Tick(MotorInput.None);
            Assert.That(_motor.IsDashing, Is.True, "nhấn sớm trong 120 ms vẫn dash khi hồi xong");
        }

        [Test]
        public void Dash_OneAirDashUntilLanding()
        {
            Place(new Vector2(0f, 30f), grounded: false);
            Tick(Dash);
            Tick(MotorInput.None, 40); // hết hồi nhưng đã dùng lượt trên không
            Assert.That(_motor.CanDash, Is.False);
            int guard = 0;
            while (!_motor.Grounded && guard++ < 400) Tick(MotorInput.None);
            Assert.That(_motor.Grounded, Is.True);
            Assert.That(_motor.CanDash, Is.True, "chạm đất là hồi dash ngay");
        }

        [Test]
        public void Dash_LandingResetsCooldownImmediately()
        {
            Place(new Vector2(0f, 0.5f), grounded: false);
            Tick(Dash);
            int guard = 0;
            while (!_motor.Grounded && guard++ < 60) Tick(MotorInput.None);
            Assert.That(_motor.DashCooldownTimer, Is.LessThanOrEqualTo(0f));
            Assert.That(_motor.CanDash, Is.True);
        }

        [Test]
        public void Dash_WallClingRestoresAirDash()
        {
            Place(new Vector2(-1f, 20f), grounded: false, floor: false, right: 0f);
            Tick(new MotorInput { MoveX = 1f, DashPressed = true });
            Tick(Right, 40);
            Assert.That(_motor.IsWallClinging, Is.True);
            Assert.That(_motor.CanDash, Is.True);
            Tick(Dash);
            Assert.That(_motor.DashDirection, Is.EqualTo(-1), "dash từ tường thì lao ra ngoài");
        }

        // --- P1-08: Tidal Bash ---

        static MotorInput BashPress => new MotorInput { BashPressed = true, BashHeld = true };
        static MotorInput BashHold => new MotorInput { BashHeld = true };

        void PlaceNearTarget()
        {
            Place(new Vector2(0f, 10f), grounded: false, floor: false);
            _query.Target = new FakeBashTarget { Position = new Vector2(0f, 10f) };
        }

        [Test]
        public void Bash_NeedsTargetInRange()
        {
            Place(new Vector2(0f, 10f), grounded: false, floor: false);
            _query.Target = new FakeBashTarget { Position = new Vector2(10f, 10f) };
            Tick(BashPress);
            Assert.That(_bash.IsAiming, Is.False);
            Assert.That(TimeScaleService.SlowMotion, Is.EqualTo(1f));
        }

        [Test]
        public void Bash_SlowsTime85PercentAndFreezesSON()
        {
            PlaceNearTarget();
            Tick(BashPress);
            Vector2 p = _body.Position;
            Tick(BashHold, 10);
            Assert.That(_bash.IsAiming, Is.True);
            Assert.That(TimeScaleService.SlowMotion, Is.EqualTo(0.15f).Within(1e-5f));
            Assert.That(_body.Position, Is.EqualTo(p));
            Assert.That(PlayerStateMachine.Evaluate(PlayerStateContext.From(_motor, 0f)), Is.EqualTo(PlayerState.Bash));
        }

        [Test]
        public void Bash_LaunchesInAimDirectionOnRelease()
        {
            PlaceNearTarget();
            Tick(BashPress);
            Tick(new MotorInput { BashHeld = true, MoveX = 1f, MoveY = 1f }, 5);
            Tick(MotorInput.None);
            Vector2 dir = new Vector2(1f, 1f).normalized;
            Assert.That(_bash.IsAiming, Is.False);
            Assert.That(TimeScaleService.SlowMotion, Is.EqualTo(1f));
            Assert.That(_query.Target.BashCount, Is.EqualTo(1));
            Assert.That(Vector2.Distance(_query.Target.LastDirection, dir), Is.LessThan(1e-4f));
            Assert.That(_motor.Velocity.x, Is.GreaterThan(0f));
            Assert.That(_motor.Velocity.y, Is.GreaterThan(0f));
            Assert.That(_body.Position.y, Is.GreaterThan(10f));
        }

        [Test]
        public void Bash_AimSupportsAny360Direction()
        {
            PlaceNearTarget();
            Tick(BashPress);
            Vector2 stick = new Vector2(Mathf.Cos(200f * Mathf.Deg2Rad), Mathf.Sin(200f * Mathf.Deg2Rad));
            Tick(new MotorInput { BashHeld = true, MoveX = stick.x, MoveY = stick.y });
            Assert.That(Vector2.Angle(_bash.AimDirection, stick), Is.LessThan(0.01f));
        }

        [Test]
        public void Bash_AutoLaunchesAfterMaxHold()
        {
            PlaceNearTarget();
            Tick(BashPress);
            int steps = 0;
            while (_bash.IsAiming && steps++ < 200) Tick(BashHold);
            Assert.That(steps * Dt, Is.EqualTo(_tuning.bashMaxHoldTime).Within(Dt * 1.5f));
            Assert.That(_query.Target.BashCount, Is.EqualTo(1));
        }

        [Test]
        public void Bash_RestoresDash()
        {
            PlaceNearTarget();
            Tick(Dash);
            Tick(MotorInput.None, 12);
            Assert.That(_motor.CanDash, Is.False);
            _query.Target.Position = _body.Position + Vector2.up * 1.6f;
            Tick(BashPress);
            Tick(MotorInput.None);
            Assert.That(_motor.CanDash, Is.True);
        }
    }

    public class HitstopTests
    {
        HitstopTuningSO _tuning;

        [SetUp]
        public void SetUp()
        {
            TimeScaleService.Reset();
            _tuning = ScriptableObject.CreateInstance<HitstopTuningSO>();
            HitstopService.Configure(_tuning);
        }

        [TearDown]
        public void TearDown()
        {
            HitstopService.Configure(null);
            TimeScaleService.Reset();
            Object.DestroyImmediate(_tuning);
        }

        [Test]
        public void Light_Freezes35ms()
        {
            HitstopService.Light();
            Assert.That(TimeScaleService.Current, Is.EqualTo(0f));
            Assert.That(TimeScaleService.Tick(0.034f), Is.EqualTo(0f));
            Assert.That(TimeScaleService.Tick(0.002f), Is.EqualTo(1f));
        }

        [Test]
        public void Heavy_Freezes85ms()
        {
            HitstopService.Heavy();
            Assert.That(TimeScaleService.Tick(0.084f), Is.EqualTo(0f));
            Assert.That(TimeScaleService.Tick(0.002f), Is.EqualTo(1f));
        }

        [Test]
        public void Overlapping_KeepsLonger()
        {
            HitstopService.Heavy();
            TimeScaleService.Tick(0.01f);
            HitstopService.Light();
            Assert.That(TimeScaleService.HitstopRemaining, Is.EqualTo(0.075f).Within(1e-5f));
        }

        [Test]
        public void HitstopDuringSlowMotion_ReturnsToSlowMotion()
        {
            TimeScaleService.SetSlowMotion(0.15f);
            HitstopService.Light();
            Assert.That(TimeScaleService.Current, Is.EqualTo(0f));
            Assert.That(TimeScaleService.Tick(0.05f), Is.EqualTo(0.15f).Within(1e-5f));
        }
    }
}
