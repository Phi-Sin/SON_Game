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
    /// <summary>GĐ2 tuần 2: combo 3 nhịp, Kỹ năng Nguyên Tố (Spirit), Tuyệt kỹ Lõi (Nộ Hoa), đạn có pool.</summary>
    public class PlayerAbilityTests
    {
        readonly List<Object> _spawned = new List<Object>();
        CombatTuningSO _combat;
        MovementTuningSO _move;
        ElementMovesetSO[] _sets;

        [SetUp]
        public void SetUp()
        {
            _combat = ScriptableObject.CreateInstance<CombatTuningSO>();
            _combat.baseCritChance = 0f; // test không ngẫu nhiên
            _combat.comboWindow = 0.1f;
            _move = ScriptableObject.CreateInstance<MovementTuningSO>();
            _spawned.Add(_combat);
            _spawned.Add(_move);
            _sets = new ElementMovesetSO[Elements.Count];
            for (int i = 0; i < Elements.Count; i++)
            {
                var m = ScriptableObject.CreateInstance<ElementMovesetSO>();
                m.element = (ElementType)(i + 1);
                m.combo = new[] { Step(0.5f), Step(1f), Step(1.5f) };
                _sets[i] = m;
                _spawned.Add(m);
            }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _spawned) if (o != null) Object.Destroy(o);
            _spawned.Clear();
            TimeScaleService.Reset();
        }

        static ComboStep Step(float damage) => new ComboStep { damage = damage, reach = new Vector2(2.6f, 2.6f), lockout = 0.05f };
        ElementMovesetSO Set(ElementType e) => _sets[(int)e - 1];

        PlayerCombat Player(Vector2 feet, ElementType start)
        {
            var go = new GameObject("SON_Test");
            go.SetActive(false);
            go.transform.position = feet;
            go.AddComponent<PlayerInputReader>();
            var c = go.AddComponent<OriMovementController>();
            var combat = go.AddComponent<PlayerCombat>();
            go.SetActive(true);
            c.Configure(_move, 0);
            combat.Configure(_combat, _sets);
            combat.Stance.Select(start);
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
        public IEnumerator Combo_CyclesThreeStepsAndResetsAfterWindow()
        {
            var p = Player(Vector2.zero, ElementType.Hoa);
            var moc = Dummy(ElementType.Moc, 2f); // Hỏa đánh Mộc: trung tính, giáp ×0.25
            yield return null;

            float armor = moc.Armor.Armor;
            float[] expected = { 0.5f, 1f, 1.5f };
            for (int i = 0; i < 3; i++)
            {
                Assert.That(p.ComboIndex, Is.EqualTo(i));
                p.Attack();
                float dealt = armor - moc.Armor.Armor;
                armor = moc.Armor.Armor;
                Assert.That(dealt, Is.EqualTo(_combat.basicDamage * expected[i] * _combat.neutralArmor).Within(1e-3f), $"nhịp {i + 1}");
            }
            Assert.That(p.ComboIndex, Is.EqualTo(0), "hết 3 nhịp thì quay về nhịp 1");

            p.Attack();
            Assert.That(p.ComboIndex, Is.EqualTo(1));
            yield return new WaitForSeconds(0.3f); // quá lockout + comboWindow
            Assert.That(p.ComboIndex, Is.EqualTo(0), "ngừng đánh thì combo về nhịp 1");
        }

        [UnityTest]
        public IEnumerator Skill_CostsSpiritAndRootsAfterThornsRise()
        {
            Set(ElementType.Moc).skill = new AbilitySpec
            {
                displayName = "Rễ Đâm Xuyên Địa", cost = 30f, cooldown = 1f, damage = 1f, armorScale = 2f,
                range = 8f, height = 2.5f, delay = 0.1f, status = 2f,
            };
            var p = Player(Vector2.zero, ElementType.Moc);
            var tho = Dummy(ElementType.Tho, 5f); // Mộc khắc Thổ
            yield return null;

            Assert.That(p.CastSkill(), Is.False, "chưa có Spirit");
            p.Vitals.GainSpirit(45f);
            Assert.That(p.CastSkill(), Is.True);
            Assert.That(p.Vitals.Spirit, Is.EqualTo(15f).Within(1e-3f));
            Assert.That(p.CastSkill(), Is.False, "đang hồi chiêu");
            Assert.That(tho.Armor.Armor, Is.EqualTo(60f), "rễ chưa trồi lên");

            yield return new WaitForSeconds(0.25f);
            Assert.That(tho.RootRemaining, Is.GreaterThan(0f), "bị trói");
            Assert.That(tho.Armor.Armor, Is.EqualTo(60f - 10f * _combat.counterArmor * 2f).Within(1e-3f), "kỹ năng phá giáp ×2");
        }

        [UnityTest]
        public IEnumerator Fireball_FliesExplodesInRadiusAndReturnsToPool()
        {
            Set(ElementType.Hoa).skill = new AbilitySpec
            {
                displayName = "Cầu Dung Nham", cost = 10f, damage = 2f, armorScale = 1f, burn = 3f, status = 2f,
                shot = new ProjectileSpec { speed = 40f, range = 14f, radius = 0.5f, blastRadius = 2.5f, muzzleHeight = 1.6f },
            };
            var p = Player(Vector2.zero, ElementType.Hoa);
            var first = Dummy(ElementType.Kim, 6f);
            var behind = Dummy(ElementType.Kim, 8f);   // trong vùng nổ
            var far = Dummy(ElementType.Kim, 12f);     // ngoài vùng nổ
            yield return null;

            p.DebugFillMeters();
            Assert.That(p.CastSkill(), Is.True);
            int created = ProjectilePool.Created;
            Assert.That(first.Armor.Armor, Is.EqualTo(60f), "đạn còn đang bay");
            yield return new WaitForSeconds(0.4f);

            Assert.That(first.Armor.Armor, Is.LessThan(60f));
            Assert.That(behind.Armor.Armor, Is.LessThan(60f), "nổ lan");
            Assert.That(far.Armor.Armor, Is.EqualTo(60f));
            Assert.That(first.BurnRemaining, Is.GreaterThan(0f), "dung nham thiêu đốt");

            p.DebugFillMeters();
            Assert.That(p.CastSkill(), Is.True);
            Assert.That(ProjectilePool.Created, Is.EqualTo(created), "viên thứ hai dùng lại viên trong pool");
        }

        [UnityTest]
        public IEnumerator TidalUltimate_ShattersFireArmorInstantly()
        {
            Set(ElementType.Thuy).ultimate = new AbilitySpec
            {
                displayName = "Hải Lưu Tịnh Hóa", cost = 100f, damage = 0.1f, armorScale = 1f, range = 8f, radius = 1f, height = 5f, delay = 0.05f,
            };
            var p = Player(Vector2.zero, ElementType.Thuy);
            var hoa = Dummy(ElementType.Hoa, 4f);
            var kim = Dummy(ElementType.Kim, 5f);
            yield return null;

            Assert.That(p.CastUltimate(), Is.False, "Nộ Hoa chưa đầy");
            p.Vitals.GainBloom(100f);
            Assert.That(p.CastUltimate(), Is.True);
            Assert.That(p.Vitals.Bloom, Is.EqualTo(0f));
            yield return new WaitForSeconds(0.2f);

            Assert.That(hoa.Armor.IsBroken, Is.True, "giáp Hỏa vỡ ngay");
            Assert.That(kim.Armor.IsBroken, Is.False, "giáp hệ khác không bị phá thẳng");
            Assert.That(kim.Armor.Armor, Is.LessThan(60f), "nhưng vẫn ăn sát thương sóng");
        }

        [UnityTest]
        public IEnumerator BladeStorm_HitsAroundSonRepeatedlyUntilItEnds()
        {
            Set(ElementType.Kim).ultimate = new AbilitySpec
            {
                displayName = "Bão Kiếm Cánh Bạc", cost = 100f, damage = 0.1f, armorScale = 1f, radius = 3f, height = 4f, duration = 0.6f, interval = 0.15f,
            };
            var p = Player(Vector2.zero, ElementType.Kim);
            var left = Dummy(ElementType.Moc, -2f);
            var right = Dummy(ElementType.Moc, 2f);
            yield return null;
            int hits = 0;
            left.Hit += (_, _) => hits++;
            right.Hit += (_, _) => hits++;

            p.Vitals.GainBloom(100f);
            Assert.That(p.CastUltimate(), Is.True);
            yield return new WaitForSeconds(0.9f);
            Assert.That(p.BladeStormRemaining, Is.LessThanOrEqualTo(0f));
            Assert.That(hits, Is.InRange(6, 12), "≈ 0.6 / 0.15 = 4 lượt × 2 bên");
            int after = hits;
            yield return new WaitForSeconds(0.3f);
            Assert.That(hits, Is.EqualTo(after), "hết bão thì thôi chém");
        }

        [UnityTest]
        public IEnumerator Bloom_FillsFromHitsShattersAndReactions()
        {
            var p = Player(Vector2.zero, ElementType.Hoa);
            Dummy(ElementType.Kim, 2f);
            yield return null;
            p.Attack(); // 1 đòn trúng
            Assert.That(p.Vitals.Bloom, Is.EqualTo(_combat.bloomPerHit).Within(1e-3f));
            p.Attack();
            p.Attack(); // vỡ giáp ở nhịp này
            Assert.That(p.Vitals.Bloom, Is.EqualTo(_combat.bloomPerHit * 3f + _combat.bloomPerShatter).Within(1e-3f));
        }
    }
}
