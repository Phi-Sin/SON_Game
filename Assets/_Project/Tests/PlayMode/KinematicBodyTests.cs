using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SON.Player;
using UnityEngine;
using UnityEngine.TestTools;

namespace SON.Tests
{
    /// <summary>Kiểm tra va chạm thật với khối 3D (Physics) và bộ điều khiển trên FixedUpdate.</summary>
    public class KinematicBodyTests
    {
        readonly List<Object> _spawned = new List<Object>();
        MovementTuningSO _tuning;

        [SetUp]
        public void SetUp()
        {
            _tuning = ScriptableObject.CreateInstance<MovementTuningSO>();
            _spawned.Add(_tuning);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _spawned) if (o != null) Object.Destroy(o);
            _spawned.Clear();
        }

        GameObject Block(Vector3 center, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.position = center;
            go.transform.localScale = size;
            _spawned.Add(go);
            return go;
        }

        /// <summary>Nền rộng có mặt trên ở y = 0.</summary>
        void Ground() => Block(new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 4f));

        KinematicBody Body(Vector2 feet)
        {
            var go = new GameObject("BodyUnderTest");
            go.transform.position = feet;
            _spawned.Add(go);
            return new KinematicBody(go.transform, _tuning.colliderSize, ~0, _tuning.ledgeCorrection, _tuning.stepHeight);
        }

        [UnityTest]
        public IEnumerator Body_LandsOnGround()
        {
            Ground();
            yield return new WaitForFixedUpdate();
            var body = Body(new Vector2(0f, 1f));
            MoveResult r = body.Move(new Vector2(0f, -2f));
            Assert.That(r.Grounded, Is.True);
            Assert.That(r.Position.y, Is.EqualTo(0f).Within(KinematicBody.Skin * 2f));
        }

        [UnityTest]
        public IEnumerator Body_StopsAtWall()
        {
            Ground();
            Block(new Vector3(3f, 2f, 0f), new Vector3(1f, 4f, 4f)); // mặt trái tường ở x = 2.5
            yield return new WaitForFixedUpdate();
            var body = Body(new Vector2(0f, 0f));
            MoveResult r = body.Move(new Vector2(5f, 0f));
            Assert.That(r.HitWallRight, Is.True);
            Assert.That(r.Position.x + _tuning.colliderSize.x * 0.5f, Is.EqualTo(2.5f).Within(KinematicBody.Skin * 2f));
        }

        // --- Bậc thấp (mép địa hình pixel) ---

        /// <summary>Bậc cao <paramref name="height"/> có mép trái ở x = 2.5, mặt trên ở y = height.</summary>
        void Step(float height) => Block(new Vector3(7.25f, (height - 0.5f) * 0.5f, 0f), new Vector3(9.5f, height + 0.5f, 4f));

        [UnityTest]
        public IEnumerator Body_WalksUpStepOf4px()
        {
            Ground();
            Step(0.25f);
            yield return new WaitForFixedUpdate();
            var body = Body(new Vector2(0f, 0f));
            MoveResult r = default;
            for (int i = 0; i < 20; i++) r = body.Move(new Vector2(0.2f, -0.05f));
            Assert.That(r.HitWallRight, Is.False, "bậc 4 px không phải tường");
            Assert.That(r.Position.x, Is.GreaterThan(3.5f));
            Assert.That(r.Position.y, Is.EqualTo(0.25f).Within(KinematicBody.Skin * 2f));
            Assert.That(r.Grounded, Is.True);
        }

        [UnityTest]
        public IEnumerator Body_StepOf8pxIsAWall()
        {
            Ground();
            Step(0.5f);
            yield return new WaitForFixedUpdate();
            var body = Body(new Vector2(0f, 0f));
            MoveResult r = body.Move(new Vector2(3f, -0.05f));
            Assert.That(r.HitWallRight, Is.True);
            Assert.That(r.Position.y, Is.EqualTo(0f).Within(KinematicBody.Skin * 2f));
        }

        [UnityTest]
        public IEnumerator Body_WalksDownStepWithoutLeavingGround()
        {
            Ground();
            Step(0.25f);
            yield return new WaitForFixedUpdate();
            var body = Body(new Vector2(3.5f, 0.25f));
            MoveResult r = default;
            for (int i = 0; i < 6; i++)
            {
                r = body.Move(new Vector2(-0.4f, -0.05f));
                Assert.That(r.Grounded, Is.True, $"bước {i}: xuống bậc vẫn bám đất");
            }
            Assert.That(r.Position.y, Is.EqualTo(0f).Within(KinematicBody.Skin * 2f));
        }

        [UnityTest]
        public IEnumerator Body_LowStepIsNotWallForCling()
        {
            Ground();
            Step(0.25f);
            yield return new WaitForFixedUpdate();
            var body = Body(new Vector2(2.5f - _tuning.colliderSize.x * 0.5f - 0.02f, 0f));
            Assert.That(body.ProbeWall(body.Position), Is.EqualTo(0), "không bám tường vào bậc thấp");
        }

        [UnityTest]
        public IEnumerator Body_ReportsWallContactForWallCling()
        {
            Block(new Vector3(3f, 10f, 0f), new Vector3(1f, 20f, 4f)); // tường đứng, mặt trái ở x = 2.5
            yield return new WaitForFixedUpdate();
            var body = Body(new Vector2(0f, 8f));
            MoveResult r = body.Move(new Vector2(5f, -0.1f));
            Assert.That(r.WallContact, Is.EqualTo(1), "sát tường phải");
            r = body.Move(new Vector2(-1f, 0f));
            Assert.That(r.WallContact, Is.EqualTo(0), "rời tường");
        }

        /// <summary>Trần có mép phải tại x = mép trái đầu SON + <paramref name="overlap"/>.</summary>
        IEnumerator JumpUnderCeilingEdge(float overlap, System.Action<MoveResult> check)
        {
            float half = _tuning.colliderSize.x * 0.5f;
            float edge = -half + overlap;
            float headY = _tuning.colliderSize.y;
            // Khối trần nằm bên trái mép, đáy cao hơn đầu 0.2 u
            Block(new Vector3(edge - 2f, headY + 0.2f + 0.5f, 0f), new Vector3(4f, 1f, 4f));
            yield return new WaitForFixedUpdate();
            var body = Body(Vector2.zero);
            check(body.Move(new Vector2(0f, 1f)));
        }

        [UnityTest]
        public IEnumerator LedgeCorrection_NudgesPastCornerWithin6px()
        {
            yield return JumpUnderCeilingEdge(0.3f, r =>
            {
                Assert.That(r.HitCeiling, Is.False);
                Assert.That(r.LedgeCorrectionApplied, Is.GreaterThan(0.29f).And.LessThanOrEqualTo(0.376f));
                Assert.That(r.Position.y, Is.EqualTo(1f).Within(1e-4f));
            });
        }

        [UnityTest]
        public IEnumerator LedgeCorrection_DoesNotApplyBeyond6px()
        {
            yield return JumpUnderCeilingEdge(0.6f, r =>
            {
                Assert.That(r.HitCeiling, Is.True);
                Assert.That(r.LedgeCorrectionApplied, Is.EqualTo(0f));
            });
        }

        class ScriptedInput : IMotorInputSource
        {
            public int Step;
            public int HoldSteps = 120;

            public MotorInput ConsumeFixedInput()
            {
                var input = new MotorInput { JumpPressed = Step == 0, JumpHeld = Step < HoldSteps };
                Step++;
                return input;
            }
        }

        [UnityTest]
        public IEnumerator Controller_FullJumpReaches4_5UnitsOnRealPhysics()
        {
            Ground();
            yield return new WaitForFixedUpdate(); // để Physics nhận vị trí/kích thước khối nền mới tạo
            var go = new GameObject("SON");
            _spawned.Add(go);
            var controller = go.AddComponent<OriMovementController>();
            controller.Configure(_tuning, ~0);
            yield return new WaitForFixedUpdate();
            Assert.That(controller.Motor.Grounded, Is.True, "SON phải đứng trên nền trước khi nhảy");

            var input = new ScriptedInput();
            controller.SetInputSource(input);
            float peak = 0f;
            for (int i = 0; i < 180; i++)
            {
                yield return new WaitForFixedUpdate();
                peak = Mathf.Max(peak, go.transform.position.y);
                if (i > 5 && controller.Motor.Grounded) break;
            }
            Assert.That(peak, Is.EqualTo(4.5f).Within(0.08f));
            Assert.That(controller.Motor.Grounded, Is.True);
        }
    }
}
