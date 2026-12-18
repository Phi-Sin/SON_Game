using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SON.Combat;
using SON.Core;
using SON.Player;
using UnityEngine;
using UnityEngine.TestTools;

namespace SON.Tests
{
    /// <summary>Đòn cơ bản của SON trúng hình nộm trước mặt, áp đúng bảng §5.2 và kích phản ứng Tương Sinh.</summary>
    public class PlayerCombatTests
    {
        readonly List<Object> _spawned = new List<Object>();
        CombatTuningSO _combat;
        MovementTuningSO _move;

        [SetUp]
        public void SetUp()
        {
            _combat = ScriptableObject.CreateInstance<CombatTuningSO>();
            _combat.baseCritChance = 0f; // test không ngẫu nhiên
            _move = ScriptableObject.CreateInstance<MovementTuningSO>();
            _spawned.Add(_combat);
            _spawned.Add(_move);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _spawned) if (o != null) Object.Destroy(o);
            _spawned.Clear();
            TimeScaleService.Reset();
        }

        PlayerCombat Player(Vector2 feet)
        {
            var go = new GameObject("SON_Test");
            go.SetActive(false);
            go.transform.position = feet;
            go.AddComponent<PlayerInputReader>();
            var c = go.AddComponent<OriMovementController>();
            var combat = go.AddComponent<PlayerCombat>();
            go.SetActive(true);
            c.Configure(_move, 0);
            combat.Configure(_combat);
            _spawned.Add(go);
            return combat;
        }

        CombatTarget Dummy(ElementType e, float x)
        {
            var go = new GameObject("Dummy_" + e);
            go.transform.position = new Vector3(x, 0f, 0f);
            var t = go.AddComponent<CombatTarget>();
            t.Configure(_combat, e, 60f, 150f);
            _spawned.Add(go);
            return t;
        }

        [UnityTest]
        public IEnumerator Attack_HitsOnlyTargetInFront()
        {
            var p = Player(Vector2.zero);
            var front = Dummy(ElementType.Kim, 2f);
            var behind = Dummy(ElementType.Kim, -2f);
            var far = Dummy(ElementType.Kim, 9f);
            yield return null;

            Assert.That(p.Stance.Current, Is.EqualTo(ElementType.Hoa), "khởi đầu bằng Tàn Hỏa");
            Assert.That(p.Attack(), Is.EqualTo(1));
            Assert.That(front.Armor.Armor, Is.EqualTo(60f - 25f).Within(1e-3f), "Hỏa khắc Kim ×2.5 vào giáp");
            Assert.That(behind.Armor.Armor, Is.EqualTo(60f));
            Assert.That(far.Armor.Armor, Is.EqualTo(60f));
            Assert.That(p.Vitals.Spirit, Is.EqualTo(_combat.spiritPerHit));
        }

        [UnityTest]
        public IEnumerator Attack_ShatterWaveDamagesNeighbours()
        {
            var p = Player(Vector2.zero);
            var a = Dummy(ElementType.Kim, 2f);
            var neighbour = Dummy(ElementType.Kim, 5.5f); // ngoài tầm chém, trong bán kính sóng nổ 4 u
            yield return null;
            for (int i = 0; i < 3; i++) p.Attack();
            Assert.That(a.Armor.IsBroken && a.Armor.IsStunned, Is.True);
            Assert.That(neighbour.Armor.Hp, Is.EqualTo(150f * (1f - _combat.shatterAoePercent)).Within(1e-3f));
            Assert.That(neighbour.Armor.Armor, Is.EqualTo(60f), "sóng nổ không trừ giáp");
        }

        [UnityTest]
        public IEnumerator SwitchingAlongSynergyRingTriggersReaction()
        {
            var p = Player(Vector2.zero);
            Dummy(ElementType.Tho, 2f);
            yield return null;
            SynergyReaction got = SynergyReaction.None;
            p.ReactionTriggered += (r, _) => got = r;

            p.Attack();                // Hỏa
            p.Stance.Cycle(+1);        // E → Thổ
            p.Attack();
            Assert.That(got, Is.EqualTo(SynergyReaction.MagmaForge));
            Assert.That(p.Vitals.Shield, Is.EqualTo(_combat.playerMaxHp * _combat.magmaShieldPercent).Within(1e-3f));

            p.Stance.Cycle(+1);        // → Kim: Tinh Luyện Bạc Sắc chờ đòn Kim kế tiếp
            p.Attack();
            Assert.That(got, Is.EqualTo(SynergyReaction.TemperedEdge));
            Assert.That(p.TemperedEdgeReady, Is.True);
            p.Attack();
            Assert.That(p.TemperedEdgeReady, Is.False, "dùng ở đòn Kim kế tiếp");
        }

        [UnityTest]
        public IEnumerator Wheel_SlowsTimeAndSelectsOnRelease()
        {
            var p = Player(Vector2.zero);
            yield return null;
            p.OpenWheel();
            Assert.That(TimeScaleService.SlowMotion, Is.EqualTo(_combat.wheelTimeScale).Within(1e-4f), "chậm 70%");
            var reader = p.GetComponent<PlayerInputReader>();
            Assert.That(reader.MovementLocked, Is.True, "cần trái dùng để chọn hệ, SON đứng yên");
            Assert.That(reader.ConsumeFixedInput().MoveX, Is.EqualTo(0f));
            p.CloseWheel(true);
            Assert.That(TimeScaleService.SlowMotion, Is.EqualTo(1f));
            Assert.That(reader.MovementLocked, Is.False);
            Assert.That(p.Stance.Current, Is.EqualTo(ElementType.Hoa), "không chọn cánh nào thì giữ nguyên hệ");
        }
    }
}
