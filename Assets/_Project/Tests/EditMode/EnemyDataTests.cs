using NUnit.Framework;
using SON.Combat;
using SON.EditorTools.Enemies;
using SON.EditorTools.VFX;
using SON.Enemies;
using SON.Progression;
using UnityEngine;

namespace SON.Tests
{
    /// <summary>GĐ2 tuần 3: dữ liệu quái Kim (spec §5.5), hồi đầy ở Đài Hoa Nhụy, túi tài nguyên, hiệu ứng báo đòn.</summary>
    public class EnemyDataTests
    {
        [Test]
        public void KimEnemy_HasTwoReadableAttacksTelegraphedWithinSpec()
        {
            EnemyDefinitionSO d = EnemyContentBuilder.EnsureKimEnemy(false);
            Assert.That(d.element, Is.EqualTo(SON.Core.ElementType.Kim));
            Assert.That(d.attacks.Length, Is.InRange(2, 3), "quái thường 2–3 đòn");
            foreach (var a in d.attacks)
            {
                Assert.That(a.telegraph, Is.InRange(0.4f, 0.6f), a.displayName + ": báo trước 0.4–0.6 s");
                Assert.That(a.damage, Is.GreaterThan(0f));
                Assert.That(a.vfx, Is.Not.Null, a.displayName + " thiếu hiệu ứng");
            }
            Assert.That(d.alert, Is.Not.Null);
            Assert.That(d.death, Is.Not.Null);
            Assert.That(d.drops.Length, Is.GreaterThan(0));
            Assert.That(d.drops[0].resource, Is.Not.Null);
            Assert.That(d.drops[0].count, Is.GreaterThan(0), "rơi số lượng cố định, không RNG");
        }

        [Test]
        public void AlertEffect_IsShortEnoughForTheTelegraph()
        {
            var alert = PixelfxImporter.LoadClip("enemy_alert");
            Assert.That(alert, Is.Not.Null);
            Assert.That(alert.Duration, Is.InRange(0.45f, 0.75f), "dấu ! phát nhanh để khớp 0.4–0.6 s");
        }

        [Test]
        public void Vitals_RestoreAllRefillsHpAndSpiritButKeepsBloom()
        {
            var v = new PlayerVitals(100f, 100f, 100f);
            v.GainBloom(40f);
            v.AddShield(20f, 5f);
            v.TakeDamage(70f);
            Assert.That(v.Hp, Is.EqualTo(50f).Within(1e-4f), "lá chắn đỡ trước");
            v.RestoreAll();
            Assert.That(v.Hp, Is.EqualTo(100f));
            Assert.That(v.Spirit, Is.EqualTo(100f));
            Assert.That(v.Shield, Is.EqualTo(0f));
            Assert.That(v.Bloom, Is.EqualTo(40f));
        }

        [Test]
        public void Inventory_AddsAndSpendsExactAmounts()
        {
            var go = new GameObject("Inv");
            var ore = ScriptableObject.CreateInstance<ResourceSO>();
            try
            {
                var inv = go.AddComponent<PlayerInventory>();
                int last = -1;
                inv.Changed += (_, _, total) => last = total;
                inv.Add(ore, 2);
                inv.Add(ore, 3);
                Assert.That(inv.Count(ore), Is.EqualTo(5));
                Assert.That(last, Is.EqualTo(5));
                Assert.That(inv.Spend(ore, 6), Is.False, "thiếu thì không trừ");
                Assert.That(inv.Spend(ore, 4), Is.True);
                Assert.That(inv.Count(ore), Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(ore);
            }
        }
    }
}
