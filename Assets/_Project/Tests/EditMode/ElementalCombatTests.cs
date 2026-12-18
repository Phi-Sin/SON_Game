using NUnit.Framework;
using SON.Combat;
using SON.Core;
using UnityEngine;

namespace SON.Tests
{
    /// <summary>GĐ2 tuần 1: ma trận Ngũ Hành, bảng sát thương §5.2, giáp & Kích Hệ, chuỗi Tương Sinh, đổi hệ.</summary>
    public class ElementalCombatTests
    {
        CombatTuningSO _t;

        [SetUp] public void SetUp() => _t = ScriptableObject.CreateInstance<CombatTuningSO>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(_t);

        const ElementType K = ElementType.Kim, M = ElementType.Moc, T = ElementType.Tho, W = ElementType.Thuy, H = ElementType.Hoa;
        const ElementRelation N = ElementRelation.Neutral, C = ElementRelation.Counter, S = ElementRelation.SameElement, R = ElementRelation.Resisted;

        // Hàng = hệ tấn công, cột = hệ phòng thủ, thứ tự Kim, Mộc, Thổ, Thủy, Hỏa (spec §5.1)
        static readonly ElementType[] Order = { K, M, T, W, H };
        static readonly ElementRelation[,] Expected =
        {
            //        Kim Mộc Thổ Thủy Hỏa
            /* Kim */ { S, C, N, N, R },
            /* Mộc */ { R, S, C, N, N },
            /* Thổ */ { N, R, S, C, N },
            /* Thủy*/ { N, N, R, S, C },
            /* Hỏa */ { C, N, N, R, S },
        };

        [Test]
        public void Matrix_All25PairsMatchSpec()
        {
            var so = ScriptableObject.CreateInstance<ElementalMatrixSO>();
            for (int a = 0; a < 5; a++)
                for (int d = 0; d < 5; d++)
                {
                    var exp = Expected[a, d];
                    Assert.That(so.EvaluateAttack(Order[a], Order[d]), Is.EqualTo(exp), $"{Order[a]} đánh {Order[d]}");
                    Assert.That(Elements.Evaluate(Order[a], Order[d]), Is.EqualTo(exp));
                }
            Assert.That(so.EvaluateAttack(ElementType.None, K), Is.EqualTo(N));
            Assert.That(so.EvaluateAttack(H, ElementType.None), Is.EqualTo(N));
            Object.DestroyImmediate(so);
        }

        [Test]
        public void Matrix_SynergyCycleMocHoaThoKimThuy()
        {
            var so = ScriptableObject.CreateInstance<ElementalMatrixSO>();
            ElementType[] ring = { M, H, T, K, W };
            int trueCount = 0;
            foreach (var a in Order)
                foreach (var b in Order)
                    if (so.IsSynergyTransition(a, b)) trueCount++;
            Assert.That(trueCount, Is.EqualTo(5));
            for (int i = 0; i < 5; i++)
            {
                Assert.That(so.IsSynergyTransition(ring[i], ring[(i + 1) % 5]), Is.True);
                Assert.That(so.IsSynergyTransition(ring[(i + 1) % 5], ring[i]), Is.False, "ngược chiều không tính");
                Assert.That(Elements.SynergyIndex(ring[i]), Is.EqualTo(i));
                Assert.That(Elements.FromSynergyIndex(i), Is.EqualTo(ring[i]));
                Assert.That(Elements.CounteredBy(Elements.Counters(ring[i])), Is.EqualTo(ring[i]));
            }
            Object.DestroyImmediate(so);
        }

        [Test]
        public void Resolver_MultipliersFollowTable52()
        {
            var c = DamageResolver.Resolve(H, K, 10f, false, _t);
            Assert.That(c.ArmorDamage, Is.EqualTo(25f).Within(1e-4f));
            Assert.That(c.HpDamage, Is.EqualTo(12.5f).Within(1e-4f));

            var n = DamageResolver.Resolve(M, K, 10f, false, _t); // Mộc đánh Kim: Kim khắc Mộc → bị khắc
            Assert.That(n.Relation, Is.EqualTo(R));
            Assert.That(n.ArmorDamage, Is.EqualTo(0f));
            Assert.That(n.HpDamage, Is.EqualTo(1.5f).Within(1e-4f));

            var neu = DamageResolver.Resolve(T, K, 10f, false, _t);
            Assert.That(neu.Relation, Is.EqualTo(N));
            Assert.That(neu.ArmorDamage, Is.EqualTo(2.5f).Within(1e-4f));
            Assert.That(neu.HpDamage, Is.EqualTo(4f).Within(1e-4f));

            var same = DamageResolver.Resolve(K, K, 10f, false, _t);
            Assert.That(same.ArmorHeal, Is.EqualTo(1f).Within(1e-4f), "hấp thụ hồi 10% giáp");
            Assert.That(same.HpDamage, Is.EqualTo(0f));

            var core = DamageResolver.Resolve(T, K, 10f, true, _t);
            Assert.That(core.BareCore, Is.True);
            Assert.That(core.HpDamage, Is.EqualTo(17.5f).Within(1e-4f), "lõi trần ×1.75 mọi đòn");
        }

        [Test]
        public void Armor_CounterHitsShatterThenStunAndExposeCore()
        {
            var a = new ElementalArmor(K, 60f, 150f, _t);
            Assert.That(a.ApplyHit(H, 10f).Shattered, Is.False);
            Assert.That(a.ApplyHit(H, 10f).Shattered, Is.False);
            var r = a.ApplyHit(H, 10f); // 3 × 25 ≥ 60
            Assert.That(r.Shattered, Is.True);
            Assert.That(a.IsBroken && a.IsStunned, Is.True);
            Assert.That(a.StunRemaining, Is.EqualTo(2.5f));
            Assert.That(a.Hp, Is.EqualTo(150f - 3 * 12.5f).Within(1e-3f));

            float hp = a.Hp;
            var core = a.ApplyHit(M, 10f); // kể cả hệ bị khắc cũng ×1.75 khi lõi trần
            Assert.That(core.Outcome.BareCore, Is.True);
            Assert.That(hp - a.Hp, Is.EqualTo(17.5f).Within(1e-3f));
        }

        [Test]
        public void Armor_SameElementAbsorbsAndResistedBarelyHurts()
        {
            var a = new ElementalArmor(W, 60f, 100f, _t);
            a.ApplyHit(T, 10f); // Thổ khắc Thủy: −25 giáp
            float armor = a.Armor;
            var abs = a.ApplyHit(W, 10f);
            Assert.That(abs.Outcome.Relation, Is.EqualTo(S));
            Assert.That(a.Armor, Is.EqualTo(armor + 1f).Within(1e-4f));
            float hp = a.Hp;
            a.ApplyHit(H, 10f); // Thủy khắc Hỏa → Hỏa đánh Thủy bị dội
            Assert.That(a.Armor, Is.EqualTo(armor + 1f).Within(1e-4f));
            Assert.That(hp - a.Hp, Is.EqualTo(1.5f).Within(1e-4f));
        }

        [Test]
        public void Armor_RecoversAfterStunAndDelay()
        {
            var a = new ElementalArmor(K, 60f, 1000f, _t);
            for (int i = 0; i < 3; i++) a.ApplyHit(H, 10f);
            Assert.That(a.IsBroken, Is.True);
            for (float t = 0f; t < _t.shatterStun + _t.armorRecoverDelay - 0.1f; t += 0.1f) a.Tick(0.1f);
            Assert.That(a.IsBroken, Is.True, "chưa hết thời gian chờ thì giáp chưa mọc");
            Assert.That(a.IsStunned, Is.False);
            for (int i = 0; i < 60; i++) a.Tick(0.1f);
            Assert.That(a.Armor, Is.EqualTo(60f), "mọc đầy lại sau ~4 s");
        }

        [Test]
        public void Armor_NoElementTakesPlainDamage()
        {
            var a = new ElementalArmor(ElementType.None, 60f, 50f, _t);
            Assert.That(a.HasArmor, Is.False);
            a.ApplyHit(K, 10f);
            Assert.That(a.Hp, Is.EqualTo(40f));
        }

        [Test]
        public void Synergy_FullCycleWithinWindowTriggersAllFiveReactions()
        {
            var s = new SynergyTracker(4f);
            Assert.That(s.RegisterHit(M, 0f), Is.EqualTo(SynergyReaction.None));
            Assert.That(s.RegisterHit(H, 1f), Is.EqualTo(SynergyReaction.Wildfire));
            Assert.That(s.RegisterHit(T, 2f), Is.EqualTo(SynergyReaction.MagmaForge));
            Assert.That(s.RegisterHit(K, 3f), Is.EqualTo(SynergyReaction.TemperedEdge));
            Assert.That(s.RegisterHit(W, 6.9f), Is.EqualTo(SynergyReaction.Condense));
            Assert.That(s.RegisterHit(M, 7f), Is.EqualTo(SynergyReaction.BloomMend));
            Assert.That(s.ChainLength, Is.EqualTo(5));
        }

        [Test]
        public void Synergy_WrongOrderOrLateBreaksChain()
        {
            var s = new SynergyTracker(4f);
            s.RegisterHit(H, 0f);
            Assert.That(s.RegisterHit(M, 1f), Is.EqualTo(SynergyReaction.None), "ngược chiều Tương Sinh");
            Assert.That(s.RegisterHit(H, 6f), Is.EqualTo(SynergyReaction.None), "quá 4 s");
            Assert.That(s.ChainLength, Is.EqualTo(0));
            s.RegisterHit(H, 7f); // cùng hệ trong cửa sổ: làm mới, không phá chuỗi
            Assert.That(s.RegisterHit(T, 10.5f), Is.EqualTo(SynergyReaction.MagmaForge));
            Assert.That(s.WindowRemaining(12f), Is.EqualTo(2.5f).Within(1e-4f));
            Assert.That(s.NextInChain, Is.EqualTo(K));
        }

        [Test]
        public void Stance_KeysAndCycleFollowSynergyRingAndSkipLocked()
        {
            var st = new ElementalStance(H, Elements.AllMask);
            Assert.That(st.Current, Is.EqualTo(H));
            Assert.That(st.Cycle(+1), Is.EqualTo(T), "E: Hỏa → Thổ");
            Assert.That(st.Cycle(-1), Is.EqualTo(H), "Q: ngược lại");
            Assert.That(st.SelectSlot(0), Is.True);
            Assert.That(st.Current, Is.EqualTo(M), "phím 1 = Mộc");
            Assert.That(st.SelectSlot(4), Is.True);
            Assert.That(st.Current, Is.EqualTo(W), "phím 5 = Thủy");

            // chỉ mở Tàn Hỏa + Kim: xoay vòng nhảy qua hệ chưa mở
            var lockedSt = new ElementalStance(H, Elements.Bit(H) | Elements.Bit(K));
            Assert.That(lockedSt.Select(M), Is.False);
            Assert.That(lockedSt.Current, Is.EqualTo(H));
            Assert.That(lockedSt.Cycle(+1), Is.EqualTo(K));
            Assert.That(lockedSt.Cycle(+1), Is.EqualTo(H));
            int changes = 0;
            lockedSt.Changed += (_, _) => changes++;
            lockedSt.Unlock(M);
            lockedSt.Select(M);
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void Wheel_PicksPetalByDirection()
        {
            Assert.That(ElementWheel.Pick(Vector2.up, 0.5f), Is.EqualTo(M), "Mộc ở đỉnh");
            Assert.That(ElementWheel.Pick(new Vector2(0.95f, 0.31f), 0.5f), Is.EqualTo(H), "Hỏa phải-trên");
            Assert.That(ElementWheel.Pick(new Vector2(-0.95f, 0.31f), 0.5f), Is.EqualTo(W), "Thủy trái-trên");
            Assert.That(ElementWheel.Pick(new Vector2(0.2f, 0.1f), 0.5f), Is.EqualTo(ElementType.None), "trong vùng chết");
        }

        [Test]
        public void Vitals_ShieldAbsorbsFirstAndExpires()
        {
            var v = new PlayerVitals(100f, 100f);
            v.AddShield(25f, 5f);
            Assert.That(v.TakeDamage(30f), Is.EqualTo(5f));
            Assert.That(v.Hp, Is.EqualTo(95f));
            v.AddShield(25f, 5f);
            v.Tick(5.1f);
            Assert.That(v.Shield, Is.EqualTo(0f));
            v.Heal(50f);
            Assert.That(v.Hp, Is.EqualTo(100f));
        }
    }
}
