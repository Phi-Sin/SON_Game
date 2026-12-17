using NUnit.Framework;
using SON.Player;
using UnityEngine;

namespace SON.Tests
{
    /// <summary>Thân giả lập: nền phẳng y = 0 với mép nền tùy chọn, không cần Physics.</summary>
    class FlatGroundBody : IMotorBody
    {
        public Vector2 Position { get; private set; }
        /// <summary>Nền chỉ tồn tại khi x &lt; LedgeX.</summary>
        public float LedgeX = float.PositiveInfinity;

        public FlatGroundBody(Vector2 start) { Position = start; }

        bool HasGroundAt(float x) => x < LedgeX;

        public MoveResult Move(Vector2 delta)
        {
            Vector2 p = Position + delta;
            bool grounded = false;
            if (HasGroundAt(p.x) && Position.y >= -0.001f && p.y <= 0f)
            {
                p.y = 0f;
                grounded = true;
            }
            Position = p;
            return new MoveResult { Position = p, Grounded = grounded };
        }

        public void Teleport(Vector2 p) => Position = p;
    }

    public class PlayerMotorTests
    {
        const float Dt = 1f / 60f;

        MovementTuningSO _tuning;
        PlayerMotor _motor;
        FlatGroundBody _body;

        [SetUp]
        public void SetUp()
        {
            _tuning = ScriptableObject.CreateInstance<MovementTuningSO>();
            _tuning.maxAirJumps = 0; // test nền tảng: chỉ nhảy từ đất; nhảy trên không test ở TraversalTests
            _body = new FlatGroundBody(Vector2.zero);
            _motor = new PlayerMotor(_tuning);
            _motor.Reset(Vector2.zero, grounded: true);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_tuning);

        void Tick(MotorInput input)
        {
            Vector2 delta = _motor.Step(input, Dt);
            _motor.ApplyResult(_body.Move(delta));
        }

        void Tick(MotorInput input, int steps)
        {
            for (int i = 0; i < steps; i++) Tick(input);
        }

        static MotorInput Press => new MotorInput { JumpPressed = true, JumpHeld = true };
        static MotorInput Hold => new MotorInput { JumpHeld = true };
        static MotorInput Right => new MotorInput { MoveX = 1f };

        /// <summary>Nhảy rồi theo dõi điểm cao nhất cho tới khi chạm đất lại.</summary>
        float MeasureJumpHeight(int holdSteps)
        {
            float peak = 0f;
            Tick(holdSteps > 0 ? Press : new MotorInput { JumpPressed = true });
            peak = Mathf.Max(peak, _body.Position.y);
            for (int i = 1; i < 240 && !_motor.Grounded; i++)
            {
                Tick(i < holdSteps ? Hold : MotorInput.None);
                peak = Mathf.Max(peak, _body.Position.y);
            }
            Assert.That(_motor.Grounded, "SON phải chạm đất lại sau cú nhảy");
            return peak;
        }

        // --- P1-02: chạy ---

        [Test]
        public void Run_ReachesMaxSpeedIn80ms()
        {
            Tick(Right, 4); // 66 ms
            Assert.That(_motor.Velocity.x, Is.LessThan(_tuning.maxRunSpeed));
            Tick(Right, 1); // 83 ms
            Assert.That(_motor.Velocity.x, Is.EqualTo(7.5f).Within(1e-4f));
        }

        [Test]
        public void Run_StopsWithin60ms()
        {
            Tick(Right, 10);
            Tick(MotorInput.None, 3); // 50 ms
            Assert.That(_motor.Velocity.x, Is.GreaterThan(0f));
            Tick(MotorInput.None, 1); // 66 ms
            Assert.That(_motor.Velocity.x, Is.EqualTo(0f));
        }

        // --- P1-03: nhảy biến thiên ---

        [Test]
        public void Jump_HeldReachesMaxHeight()
        {
            Assert.That(MeasureJumpHeight(holdSteps: 120), Is.EqualTo(4.5f).Within(0.05f));
        }

        [Test]
        public void Jump_TapReachesMinHeight()
        {
            Assert.That(MeasureJumpHeight(holdSteps: 0), Is.EqualTo(2.2f).Within(0.05f));
        }

        [Test]
        public void Jump_ShortHoldStillNearMinHeight()
        {
            // Giữ 3 bước (50 ms) rồi thả: vẫn là cú nhảy ngắn 2.2 u
            Assert.That(MeasureJumpHeight(holdSteps: 3), Is.EqualTo(2.2f).Within(0.05f));
        }

        [Test]
        public void Jump_MidHoldIsBetweenMinAndMax()
        {
            float h = MeasureJumpHeight(holdSteps: 14);
            Assert.That(h, Is.GreaterThan(2.4f).And.LessThan(4.4f));
        }

        // --- P1-03: coyote time ---

        [Test]
        public void Coyote_JumpAllowed100msAfterLeavingLedge()
        {
            _body.LedgeX = 0.01f;
            Tick(Right, 1); // rời mép
            Assert.That(_motor.Grounded, Is.False);
            Tick(MotorInput.None, 5); // ~100 ms trên không
            Tick(Press);
            Assert.That(_motor.JumpedThisStep, Is.True);
            Assert.That(_motor.Velocity.y, Is.GreaterThan(0f));
        }

        [Test]
        public void Coyote_JumpRejected130msAfterLeavingLedge()
        {
            _body.LedgeX = 0.01f;
            Tick(Right, 1);
            Tick(MotorInput.None, 7); // ~133 ms
            Tick(Press);
            Assert.That(_motor.JumpedThisStep, Is.False);
            Assert.That(_motor.Velocity.y, Is.LessThan(0f));
        }

        [Test]
        public void Coyote_NoDoubleJumpAfterRealJump()
        {
            Tick(Press);
            Tick(Press);
            Assert.That(_motor.JumpedThisStep, Is.False);
        }

        // --- P1-03: jump buffer ---

        void FallFrom(float height)
        {
            _body.Teleport(new Vector2(0f, height));
            _motor.Reset(new Vector2(0f, height), grounded: false);
        }

        int StepsUntilGrounded(int max = 300)
        {
            int n = 0;
            while (!_motor.Grounded && n < max) { Tick(MotorInput.None); n++; }
            return n;
        }

        [Test]
        public void Buffer_PressJust100msBeforeLandingStillJumps()
        {
            FallFrom(6f);
            int landing = StepsUntilGrounded();
            FallFrom(6f);
            Tick(MotorInput.None, landing - 6); // nhấn ~100 ms trước khi chạm đất
            Tick(Press);
            for (int i = 0; i < 12 && !_motor.JumpedThisStep; i++) Tick(Hold);
            Assert.That(_motor.JumpedThisStep, Is.True, "Buffer 120 ms phải giữ được phím nhảy");
        }

        [Test]
        public void Buffer_PressTooEarlyIsIgnored()
        {
            FallFrom(6f);
            int landing = StepsUntilGrounded();
            FallFrom(6f);
            Tick(MotorInput.None, landing - 10); // ~166 ms trước khi chạm đất
            Tick(Press);
            for (int i = 0; i < 12; i++)
            {
                Tick(Hold);
                Assert.That(_motor.JumpedThisStep, Is.False);
            }
            Assert.That(_motor.Grounded, Is.True);
        }

        // --- P1-04: apex hang & fast fall ---

        [Test]
        public void Gravity_ReducedAtApex()
        {
            Tick(Press);
            int guard = 0;
            while (_motor.Velocity.y >= _tuning.apexVelocityThreshold && guard++ < 120) Tick(Hold);
            Tick(Hold);
            Assert.That(_motor.GravityScale, Is.EqualTo(0.6f).Within(1e-4f));
        }

        /// <summary>Rơi tới khi vừa ra khỏi vùng đỉnh (bước rơi nhanh đầu tiên).</summary>
        void FallUntilFastFall()
        {
            int guard = 0;
            while (_motor.Velocity.y > -_tuning.apexVelocityThreshold && guard++ < 60) Tick(MotorInput.None);
            Tick(MotorInput.None);
        }

        [Test]
        public void Gravity_FastFallStartsAt1_45()
        {
            FallFrom(30f);
            FallUntilFastFall();
            Assert.That(_motor.GravityScale, Is.EqualTo(1.45f).Within(1e-4f));
        }

        [Test]
        public void Gravity_IncreasesTheLongerSONFalls()
        {
            FallFrom(60f);
            FallUntilFastFall();
            float previous = _motor.GravityScale;
            for (int i = 0; i < 20; i++)
            {
                Tick(MotorInput.None);
                Assert.That(_motor.GravityScale, Is.GreaterThan(previous), $"bước {i}");
                previous = _motor.GravityScale;
            }
        }

        [Test]
        public void Gravity_FallRampCapsAtMax()
        {
            FallFrom(200f);
            FallUntilFastFall();
            Tick(MotorInput.None, 60); // 1 s > thời gian tăng 0.6 s
            Assert.That(_motor.GravityScale, Is.EqualTo(_tuning.maxFallGravityMultiplier).Within(1e-4f));
        }

        [Test]
        public void Gravity_RampResetsAfterLanding()
        {
            FallFrom(20f);
            int guard = 0;
            while (!_motor.Grounded && guard++ < 300) Tick(MotorInput.None);
            Assert.That(_motor.FallTime, Is.EqualTo(0f));
            Tick(new MotorInput { JumpPressed = true }); // nhảy ngắn rồi rơi lại: bắt đầu lại từ 1.45
            guard = 0;
            while (_motor.Velocity.y > -_tuning.apexVelocityThreshold && guard++ < 120) Tick(MotorInput.None);
            Tick(MotorInput.None);
            Assert.That(_motor.GravityScale, Is.EqualTo(1.45f).Within(1e-4f));
        }

        [Test]
        public void Gravity_FallSpeedIsCapped()
        {
            FallFrom(200f);
            Tick(MotorInput.None, 200);
            Assert.That(_motor.Velocity.y, Is.GreaterThanOrEqualTo(-_tuning.maxFallSpeed - 1e-4f));
        }

        // --- P1-01: máy trạng thái ---

        [Test]
        public void StateMachine_FollowsIdleRunJumpFallIdle()
        {
            var fsm = new PlayerStateMachine();
            void Step(MotorInput input)
            {
                Tick(input);
                fsm.Tick(PlayerStateContext.From(_motor, input.MoveX), Dt);
            }

            Step(MotorInput.None);
            Assert.That(fsm.Current, Is.EqualTo(PlayerState.Idle));
            Step(Right);
            Assert.That(fsm.Current, Is.EqualTo(PlayerState.Run));
            Step(Press);
            Assert.That(fsm.Current, Is.EqualTo(PlayerState.Jump));
            int guard = 0;
            while (_motor.Velocity.y > 0f && guard++ < 120) Step(Hold);
            Step(Hold);
            Assert.That(fsm.Current, Is.EqualTo(PlayerState.Fall));
            guard = 0;
            while (!_motor.Grounded && guard++ < 240) Step(MotorInput.None);
            Step(MotorInput.None);
            Step(MotorInput.None);
            Assert.That(fsm.Current, Is.EqualTo(PlayerState.Idle));
        }

        [Test]
        public void JumpMath_LaunchVelocityAccountsForApexHang()
        {
            float g = _tuning.Gravity;
            float v = JumpMath.LaunchVelocity(4.5f, g, 1.5f, 0.4f);
            float h = (v * v - 1.5f * 1.5f) / (2f * g) + 1.5f * 1.5f / (2f * g * 0.6f);
            Assert.That(h, Is.EqualTo(4.5f).Within(1e-4f));
        }
    }
}
