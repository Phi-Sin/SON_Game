using NUnit.Framework;
using SON.Core;
using SON.Player;
using SON.Traversal;
using UnityEngine;

namespace SON.Tests
{
    class FakeAnchor : IGrappleAnchor
    {
        public Vector2 Position { get; set; }
        public bool Highlighted;
        public int Latches;
        public void SetHighlighted(bool on) => Highlighted = on;
        public void OnLatched() => Latches++;
    }

    class FakeAnchorQuery : IGrappleAnchorQuery
    {
        public FakeAnchor Anchor;
        public bool TryFindBest(Vector2 center, float radius, int worldMask, out IGrappleAnchor anchor)
        {
            anchor = Anchor != null && (Anchor.Position - center).magnitude <= radius ? Anchor : null;
            return anchor != null;
        }
    }

    /// <summary>GĐ3 tuần 1 (P3-01..03): bộ kỹ năng, khóa kỹ năng trong motor, Đập Đất, Cột Hổ Phách, đu dây leo.</summary>
    public class KeyLockTests
    {
        const float Dt = 1f / 60f;
        MovementTuningSO _tuning;
        PlayerMotor _motor;
        WalledBody _body;
        VineGrapple _grapple;
        FakeAnchorQuery _anchors;

        [SetUp]
        public void SetUp()
        {
            _tuning = ScriptableObject.CreateInstance<MovementTuningSO>();
            _motor = new PlayerMotor(_tuning);
            _anchors = new FakeAnchorQuery();
            _grapple = new VineGrapple(_tuning, _anchors, 0);
            Place(Vector2.zero, true);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_tuning);

        void Place(Vector2 p, bool grounded, bool floor = true, float right = float.PositiveInfinity)
        {
            _body = new WalledBody(p) { HasFloor = floor, RightLimit = right };
            _motor.Reset(p, grounded);
        }

        void Tick(MotorInput input)
        {
            Vector2 center = _body.Position + Vector2.up * (_tuning.colliderSize.y * 0.5f);
            _grapple.Tick(input, _motor, center, Dt, false);
            Vector2 delta = _motor.Step(input, Dt);
            _motor.ApplyResult(_body.Move(delta));
        }

        void Tick(MotorInput input, int steps)
        {
            for (int i = 0; i < steps; i++) Tick(input);
        }

        static MotorInput DownDash => new MotorInput { MoveY = -1f, DashPressed = true };
        static MotorInput Down => new MotorInput { MoveY = -1f };

        // ---------- AbilitySet ----------

        [Test]
        public void AbilitySet_GrantsAbilitiesAndElementsAndReportsChanges()
        {
            var set = new AbilitySet(Ability.Dash, Elements.Bit(ElementType.Hoa));
            int changes = 0;
            set.Changed += () => changes++;
            Assert.That(set.Has(Ability.WallCling), Is.False);
            Assert.That(set.HasElement(ElementType.Kim), Is.False);

            Assert.That(set.Grant(Ability.WallCling, Elements.Bit(ElementType.Kim)), Is.True);
            Assert.That(set.Has(Ability.WallCling) && set.Has(Ability.Dash), Is.True);
            Assert.That(set.HasElement(ElementType.Kim) && set.HasElement(ElementType.Hoa), Is.True);
            Assert.That(set.Grant(Ability.WallCling, Elements.Bit(ElementType.Kim)), Is.False, "nhận lại thứ đã có thì không đổi");
            Assert.That(changes, Is.EqualTo(1));

            set.Revoke(Ability.WallCling);
            Assert.That(set.Has(Ability.WallCling), Is.False);
            Assert.That(set.Has(Ability.VineGrapple | Ability.BloomJump), Is.False, "Has với nhiều cờ cần đủ cả");
        }

        [Test]
        public void Matrix_EveryRegionAbilityHasItsElement()
        {
            Assert.That(Abilities.Element(Ability.WallCling), Is.EqualTo(ElementType.Kim));
            Assert.That(Abilities.Element(Ability.VineGrapple), Is.EqualTo(ElementType.Moc));
            Assert.That(Abilities.Element(Ability.SeismicSlam), Is.EqualTo(ElementType.Tho));
            Assert.That(Abilities.Element(Ability.TidalBash), Is.EqualTo(ElementType.Thuy));
            Assert.That(Abilities.Element(Ability.ThermalGlide), Is.EqualTo(ElementType.Hoa));
            for (int i = 0; i < Abilities.Count; i++)
            {
                Assert.That(Abilities.DisplayName(Abilities.At(i)), Is.Not.Empty);
                Assert.That(Abilities.All & Abilities.At(i), Is.EqualTo(Abilities.At(i)));
            }
        }

        // ---------- Khóa kỹ năng trong motor ----------

        [Test]
        public void LockedBloomJump_NoAirJumps()
        {
            _motor.AirJumpLimit = 0;
            Place(new Vector2(0f, 20f), false, floor: false);
            Tick(MotorInput.None, 3);
            float vy = _motor.Velocity.y;
            Tick(new MotorInput { JumpPressed = true, JumpHeld = true });
            Assert.That(_motor.AirJumpedThisStep, Is.False);
            Assert.That(_motor.Velocity.y, Is.LessThan(vy), "không có Nhảy Kép: bấm nhảy trên không thì vẫn rơi");

            _motor.AirJumpLimit = 2;
            Place(new Vector2(0f, 20f), false, floor: false);
            Tick(MotorInput.None, 3);
            Tick(new MotorInput { JumpPressed = true, JumpHeld = true });
            Assert.That(_motor.AirJumpedThisStep, Is.True);
        }

        [Test]
        public void LockedWallCling_CannotClingOrWallJump()
        {
            _motor.WallClingEnabled = false;
            Place(new Vector2(0f, 20f), false, floor: false, right: 0f);
            Tick(new MotorInput { MoveX = 1f }, 2);
            Tick(new MotorInput { GrabHeld = true, MoveX = 1f }, 5);
            Assert.That(_motor.IsWallClinging, Is.False, "chưa có Bám Tường thì không bám");
            Tick(new MotorInput { JumpPressed = true, JumpHeld = true, MoveX = 1f });
            Assert.That(_motor.WallJumpedThisStep, Is.False, "chưa có Bám Tường thì không bật tường");
        }

        // ---------- Đập Đất Địa Chấn ----------

        [Test]
        public void Slam_DownDashInAir_DivesStraightDownAndLands()
        {
            Place(new Vector2(0f, 10f), false);
            Tick(new MotorInput { MoveX = 1f }, 3);
            Tick(DownDash);
            Assert.That(_motor.IsSlamming, Is.True);
            Assert.That(_motor.IsDashing, Is.False, "giữ xuống + Dash trên không là Đập Đất, không phải lướt ngang");
            float x = _body.Position.x;
            int steps = 0;
            bool landed = false;
            float maxSpeed = 0f;
            while (steps++ < 120 && !landed)
            {
                Tick(Down);
                maxSpeed = Mathf.Max(maxSpeed, -_motor.Velocity.y);
                landed = _motor.SlamLandedThisStep;
            }
            Assert.That(landed, Is.True);
            Assert.That(_body.Position.x, Is.EqualTo(x).Within(0.001f), "lao thẳng xuống");
            Assert.That(maxSpeed, Is.EqualTo(_tuning.slamSpeed).Within(0.01f));
            Assert.That(steps * Dt, Is.LessThan(10f / _tuning.slamSpeed + _tuning.slamWindup + 0.1f));
            Assert.That(_motor.IsSlamming, Is.False);
        }

        [Test]
        public void Slam_Locked_DownDashIsANormalDash()
        {
            _motor.SlamEnabled = false;
            Place(new Vector2(0f, 10f), false);
            Tick(MotorInput.None);
            Tick(DownDash);
            Assert.That(_motor.IsSlamming, Is.False);
            Assert.That(_motor.IsDashing, Is.True);
        }

        [Test]
        public void Slam_ContinueAfterBreakingFloorKeepsDiving()
        {
            Place(new Vector2(0f, 4f), false);
            Tick(DownDash);
            for (int i = 0; i < 60 && !_motor.SlamLandedThisStep; i++) Tick(Down);
            Assert.That(_motor.SlamLandedThisStep, Is.True);
            _body.HasFloor = false; // sàn nứt vỡ
            _motor.ContinueSlam();
            Tick(Down);
            Assert.That(_motor.IsSlamming, Is.True);
            Assert.That(_motor.Velocity.y, Is.EqualTo(-_tuning.slamSpeed).Within(0.01f), "không khựng lại lần nữa");
        }

        // ---------- Cột Hổ Phách ----------

        [Test]
        public void Pillar_DownDashOnGroundRequestsPillarAndLaunchUpReachesHeight()
        {
            Tick(MotorInput.None);
            Tick(DownDash);
            Assert.That(_motor.PillarRequestedThisStep, Is.True);
            Assert.That(_motor.IsDashing, Is.False);
            _motor.LaunchUp(_tuning.LaunchVelocityFor(5.7f));
            float peak = 0f;
            for (int i = 0; i < 120; i++)
            {
                Tick(MotorInput.None); // thả nhảy cũng không bị cắt
                peak = Mathf.Max(peak, _body.Position.y);
            }
            Assert.That(peak, Is.EqualTo(5.7f).Within(0.15f));

            _motor.PillarReady = false;
            Place(Vector2.zero, true);
            Tick(MotorInput.None);
            Tick(DownDash);
            Assert.That(_motor.PillarRequestedThisStep, Is.False, "đang hồi thì không dựng");
        }

        // ---------- Móc Dây Leo ----------

        [Test]
        public void Grapple_LatchesSwingsAsPendulumAndReleasesWithMomentum()
        {
            Place(new Vector2(0f, 10f), false, floor: false);
            _motor.AirJumpLimit = 2;
            _anchors.Anchor = new FakeAnchor { Position = new Vector2(6f, 16f) };
            Tick(MotorInput.None);
            Assert.That(_anchors.Anchor.Highlighted, Is.True, "nụ hoa trong tầm thì sáng lên");
            Tick(new MotorInput { BashPressed = true, BashHeld = true });
            Assert.That(_motor.IsGrappling, Is.True);
            Assert.That(_anchors.Anchor.Latches, Is.EqualTo(1));


            float minX = float.MaxValue, maxX = float.MinValue, worst = 0f;
            for (int i = 0; i < 180; i++)
            {
                Tick(new MotorInput { BashHeld = true });
                Vector2 c = _body.Position + Vector2.up * (_tuning.colliderSize.y * 0.5f);
                worst = Mathf.Max(worst, (c - _anchors.Anchor.Position).magnitude - _motor.RopeLength);
                minX = Mathf.Min(minX, _body.Position.x);
                maxX = Mathf.Max(maxX, _body.Position.x);
            }
            Assert.That(worst, Is.LessThan(0.01f), "dây không giãn");
            Assert.That(maxX, Is.GreaterThan(_anchors.Anchor.Position.x + 3f), "đu sang phía bên kia nụ hoa");
            Assert.That(minX, Is.LessThan(_anchors.Anchor.Position.x - 3f));

            // đẩy đà về bên phải rồi thả: giữ đà ngang, hồi lượt nhảy trên không
            for (int i = 0; i < 400; i++)
            {
                Tick(new MotorInput { BashHeld = true, MoveX = 1f });
                if (_body.Position.x > _anchors.Anchor.Position.x && _motor.Velocity.x > 6f) break;
            }
            float vx = _motor.Velocity.x;
            Assert.That(vx, Is.GreaterThan(6f));
            Tick(MotorInput.None);
            Assert.That(_motor.IsGrappling, Is.False);

            Assert.That(_motor.Velocity.x, Is.GreaterThan(vx * 0.9f), "buông dây giữ đà văng");
            Assert.That(_motor.AirJumpsLeft, Is.EqualTo(2));
        }

        [Test]
        public void Grapple_JumpWhileSwingingReleasesUpward()
        {
            Place(new Vector2(0f, 10f), false, floor: false);
            _anchors.Anchor = new FakeAnchor { Position = new Vector2(0f, 16f) };
            Tick(new MotorInput { BashPressed = true, BashHeld = true });
            Tick(new MotorInput { BashHeld = true }, 20);
            Tick(new MotorInput { BashHeld = true, JumpPressed = true, JumpHeld = true });
            Assert.That(_motor.IsGrappling, Is.False);
            Assert.That(_motor.Velocity.y, Is.GreaterThan(0f));
        }

        [Test]
        public void Grapple_LockedOrBashFirst_DoesNotLatch()
        {
            Place(new Vector2(0f, 10f), false, floor: false);
            _anchors.Anchor = new FakeAnchor { Position = new Vector2(3f, 15f) };
            _grapple.Enabled = false;
            Tick(new MotorInput { BashPressed = true, BashHeld = true });
            Assert.That(_motor.IsGrappling, Is.False, "chưa có Móc Dây Leo");
            _grapple.Enabled = true;
            Vector2 center = _body.Position + Vector2.up * 1.6f;
            _grapple.Tick(new MotorInput { BashPressed = true, BashHeld = true }, _motor, center, Dt, true);
            Assert.That(_motor.IsGrappling, Is.False, "có mục tiêu Bash thì nút nhường cho Bash");
        }
    }
}
