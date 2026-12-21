using NUnit.Framework;
using SON.Player;
using UnityEngine;

namespace SON.Tests
{
    /// <summary>GĐ3 tuần 2 (P3-04..05): bơi, Lặn Sâu, Lướt Nước, dòng chảy, Lướt Khí Nóng, luồng khí nóng, Chân Hỏa.</summary>
    public class WaterFireTests
    {
        const float Dt = 1f / 60f;
        MovementTuningSO _t;
        PlayerMotor _m;
        WalledBody _body;

        // nước: mặt nước y = 0, sâu tới -40
        Rect _water = new Rect(-200f, -40f, 400f, 40f);
        Rect _current;
        Vector2 _flow;
        Rect _updraft;
        float _updraftStrength;

        [SetUp]
        public void SetUp()
        {
            _t = ScriptableObject.CreateInstance<MovementTuningSO>();
            _m = new PlayerMotor(_t);
            _water = new Rect(-200f, -40f, 400f, 40f);
            _current = Rect.zero;
            _updraft = Rect.zero;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_t);

        float Half => _t.colliderSize.y * 0.5f;
        float CenterY => _body.Position.y + Half;

        void PlaceCenter(Vector2 center, bool water = true)
        {
            Vector2 feet = center - Vector2.up * Half;
            _body = new WalledBody(feet) { HasFloor = false };
            _m.Reset(feet, false);
            if (!water) _water = Rect.zero;
        }

        EnvironmentSample Env(Vector2 c)
        {
            var s = EnvironmentSample.None;
            if (_water.Contains(c)) { s.InWater = true; s.WaterSurfaceY = Mathf.Max(s.WaterSurfaceY, _water.yMax); }
            if (_current.Contains(c)) { s.InWater = true; s.Current += _flow; }
            if (_updraft.Contains(c)) s.Updraft += _updraftStrength;
            return s;
        }

        void Tick(MotorInput input)
        {
            Vector2 c = _body.Position + Vector2.up * Half;
            _m.SetEnvironment(Env(c));
            Vector2 d = _m.Step(input, Dt);
            _m.ApplyResult(_body.Move(d));
        }

        void Tick(MotorInput input, int steps)
        {
            for (int i = 0; i < steps; i++) Tick(input);
        }

        // ---------- Nước ----------

        [Test]
        public void Swim_WithoutDive_FloatsToSurfaceAndCannotDive()
        {
            _m.DiveEnabled = false;
            PlaceCenter(new Vector2(0f, -8f));
            Tick(new MotorInput { MoveY = -1f }, 240);
            Assert.That(_m.IsSwimming, Is.True);
            Assert.That(CenterY, Is.EqualTo(-_t.floatDepth).Within(0.12f), "chưa có Lặn Sâu: nổi lên mặt nước dù giữ xuống");
        }

        [Test]
        public void Swim_WithDive_SwimsDownAndHoldsDepth()
        {
            PlaceCenter(new Vector2(0f, -3f));
            Tick(new MotorInput { MoveY = -1f }, 60);
            float deep = CenterY;
            Assert.That(deep, Is.LessThan(-6f), "Lặn Sâu: bơi xuống được");
            Tick(MotorInput.None, 60);
            Assert.That(CenterY, Is.EqualTo(deep).Within(0.6f), "thả phím thì lơ lửng tại chỗ");
        }

        [Test]
        public void EnteringWater_SlowsTheFallAndRefillsAirJumps()
        {
            PlaceCenter(new Vector2(0f, 6f));
            int steps = 0;
            float before = 0f;
            while (!_m.IsSwimming && steps++ < 200)
            {
                before = _m.Velocity.y;
                Tick(MotorInput.None);
            }
            Assert.That(_m.EnteredWaterThisStep, Is.True);
            Assert.That(before, Is.LessThan(-15f));
            Assert.That(_m.Velocity.y, Is.GreaterThan(before * 0.5f), "nước hãm cú rơi");
            Assert.That(_m.AirJumpsLeft, Is.EqualTo(_m.AirJumpLimit));
        }

        [Test]
        public void HydroDash_MovesFastInAnyDirection()
        {
            PlaceCenter(new Vector2(0f, -15f));
            Vector2 start = _body.Position;
            Tick(new MotorInput { MoveX = 1f, MoveY = 1f, DashPressed = true });
            Assert.That(_m.IsHydroDashing, Is.True);
            int steps = Mathf.CeilToInt(_t.hydroDashDuration / Dt);
            Tick(new MotorInput { MoveX = 1f, MoveY = 1f }, steps - 1);
            Vector2 moved = _body.Position - start;
            Assert.That(moved.magnitude, Is.EqualTo(_t.hydroDashDistance).Within(0.5f));
            Assert.That(Vector2.Angle(moved, new Vector2(1f, 1f)), Is.LessThan(5f), "lướt chéo đúng hướng phím");
        }

        [Test]
        public void HydroDash_Locked_DashDoesNothingUnderwater()
        {
            _m.HydroDashEnabled = false;
            _m.DiveEnabled = false;
            PlaceCenter(new Vector2(0f, -0.35f));
            Vector2 start = _body.Position;
            Tick(new MotorInput { DashPressed = true });
            Tick(MotorInput.None, 15);
            Assert.That(_m.IsHydroDashing, Is.False);
            Assert.That((_body.Position - start).magnitude, Is.LessThan(0.5f));
        }

        [Test]
        public void HydroDash_UpThroughSurface_LaunchesHighOutOfWater()
        {
            PlaceCenter(new Vector2(0f, -2.5f));
            Tick(new MotorInput { MoveY = 1f, DashPressed = true });
            float peak = float.MinValue;
            for (int i = 0; i < 90; i++)
            {
                Tick(new MotorInput { MoveY = 1f });
                peak = Mathf.Max(peak, _body.Position.y);
            }
            Assert.That(peak, Is.GreaterThan(3.5f), "lướt nước vọt khỏi mặt nước bay cao");
        }

        [Test]
        public void WaterJump_AtSurface_JumpsOut()
        {
            _m.DiveEnabled = false;
            PlaceCenter(new Vector2(0f, -_t.floatDepth));
            Tick(MotorInput.None, 10);
            Tick(new MotorInput { JumpPressed = true, JumpHeld = true });
            float peak = float.MinValue;
            for (int i = 0; i < 60; i++)
            {
                Tick(new MotorInput { JumpHeld = true });
                peak = Mathf.Max(peak, _body.Position.y);
            }
            Assert.That(peak, Is.GreaterThan(_t.waterJumpHeight - Half - 0.8f), "nhảy khỏi mặt nước");
            Assert.That(peak, Is.GreaterThan(0.8f));
        }

        [Test]
        public void Current_PushesSwimmerBack_HydroDashBeatsIt()
        {
            _current = new Rect(-200f, -40f, 400f, 40f);
            _flow = new Vector2(-7f, 0f);
            PlaceCenter(new Vector2(0f, -10f));
            float x0 = _body.Position.x;
            Tick(new MotorInput { MoveX = 1f }, 60);
            Assert.That(_body.Position.x, Is.LessThan(x0 - 1f), "bơi thường thua dòng chảy xiết");

            float x1 = _body.Position.x;
            for (int i = 0; i < 4; i++)
            {
                Tick(new MotorInput { MoveX = 1f, DashPressed = true });
                Tick(new MotorInput { MoveX = 1f }, 24);
            }
            Assert.That(_body.Position.x, Is.GreaterThan(x1 + 8f), "lướt nước vượt dòng chảy");
        }

        // ---------- Lướt Khí Nóng ----------

        [Test]
        public void Glide_HoldGrabWhileFalling_CapsFallSpeed()
        {
            PlaceCenter(new Vector2(0f, 60f), water: false);
            Tick(MotorInput.None, 30);
            Tick(new MotorInput { GrabHeld = true, MoveX = 1f }, 60);
            Assert.That(_m.IsGliding, Is.True);
            Assert.That(_m.Velocity.y, Is.GreaterThanOrEqualTo(-_t.glideFallSpeed - 0.01f));
            Assert.That(_m.Velocity.x, Is.EqualTo(_t.glideSpeed).Within(0.1f));
        }

        [Test]
        public void Glide_Locked_FallsNormally()
        {
            _m.GlideEnabled = false;
            PlaceCenter(new Vector2(0f, 60f), water: false);
            Tick(new MotorInput { GrabHeld = true }, 60);
            Assert.That(_m.IsGliding, Is.False);
            Assert.That(_m.Velocity.y, Is.LessThan(-15f));
        }

        [Test]
        public void Glide_InUpdraft_Rises_WithoutGlide_Falls()
        {
            _updraft = new Rect(-5f, -100f, 10f, 200f);
            _updraftStrength = 40f;
            PlaceCenter(new Vector2(0f, 20f), water: false);
            Tick(new MotorInput { GrabHeld = true }, 90);
            Assert.That(CenterY, Is.GreaterThan(24f), "lướt trong luồng khí nóng thì bay lên");
            Assert.That(_m.Velocity.y, Is.LessThanOrEqualTo(_t.glideRiseSpeed + 0.01f));

            PlaceCenter(new Vector2(0f, 20f), water: false);
            Tick(MotorInput.None, 60);
            Assert.That(CenterY, Is.LessThan(10f), "không lướt thì rơi xuyên qua");
        }

        // ---------- Chân Hỏa ----------

        [Test]
        public void SolarBurst_UpDashInAir_LaunchesOncePerAirtime()
        {
            PlaceCenter(new Vector2(0f, 40f), water: false);
            Tick(MotorInput.None, 20);
            float y0 = _body.Position.y;
            Tick(new MotorInput { MoveY = 1f, DashPressed = true });
            Assert.That(_m.SolarBurstThisStep, Is.True);
            float peak = y0;
            for (int i = 0; i < 60; i++)
            {
                Tick(MotorInput.None);
                peak = Mathf.Max(peak, _body.Position.y);
            }
            Assert.That(peak - y0, Is.EqualTo(_t.solarBurstHeight).Within(0.35f));
            Assert.That(_m.SolarAvailable, Is.False);

            Tick(new MotorInput { MoveY = 1f, DashPressed = true });
            Assert.That(_m.SolarBurstThisStep, Is.False, "mỗi lần lên không chỉ một lần");
        }

        [Test]
        public void SolarBurst_Locked_UpDashIsANormalDash()
        {
            _m.SolarEnabled = false;
            PlaceCenter(new Vector2(0f, 40f), water: false);
            Tick(MotorInput.None, 10);
            Tick(new MotorInput { MoveY = 1f, DashPressed = true });
            Assert.That(_m.SolarBurstThisStep, Is.False);
            Assert.That(_m.IsDashing, Is.True);
        }
    }
}
