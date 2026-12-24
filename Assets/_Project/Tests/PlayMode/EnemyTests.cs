using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SON.Combat;
using SON.Core;
using SON.Enemies;
using SON.Player;
using SON.Progression;
using SON.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SON.Tests
{
    /// <summary>
    /// GĐ2 tuần 3: AI quái (báo trước rồi mới đánh, choáng cắt đòn, khựng), máu SON (bất tử ngắn, rơi vực, ngã và hồi sinh
    /// ở Đài Hoa Nhụy), đồ rơi được nhặt, ổ khóa chống ức chế.
    /// </summary>
    public class EnemyTests
    {
        const int World = 1; // layer Default
        readonly List<Object> _spawned = new List<Object>();
        CombatTuningSO _combat;
        MovementTuningSO _move;
        EnemyDefinitionSO _def;
        ResourceSO _ore;

        [SetUp]
        public void SetUp()
        {
            _combat = ScriptableObject.CreateInstance<CombatTuningSO>();
            _combat.baseCritChance = 0f;
            _combat.deathDelay = 0.3f;
            _move = ScriptableObject.CreateInstance<MovementTuningSO>();
            _ore = ScriptableObject.CreateInstance<ResourceSO>();
            _def = ScriptableObject.CreateInstance<EnemyDefinitionSO>();
            _def.element = ElementType.Kim;
            _def.maxArmor = 60f;
            _def.maxHp = 120f;
            _def.patrolRadius = 0f;
            _def.contactDamage = 0f;
            _def.attacks = new[]
            {
                new EnemyAttackSpec
                {
                    displayName = "swipe", kind = EnemyAttackKind.Swipe, triggerRange = 1.5f, telegraph = 0.5f,
                    active = 0.2f, recovery = 0.3f, damage = 10f, knockback = 1f, reach = new Vector2(2.4f, 2.4f),
                },
            };
            _def.drops = new[] { new EnemyDrop { resource = _ore, count = 2 } };
            _spawned.AddRange(new Object[] { _combat, _move, _ore, _def });

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(80f, 1f, 4f);
            _spawned.Add(floor);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            ResourcePickup.ClearAll();
            foreach (var o in _spawned) if (o != null) Object.Destroy(o);
            _spawned.Clear();
            TimeScaleService.Reset();
        }

        PlayerCombat Player(float x)
        {
            var go = new GameObject("SON_Test");
            go.SetActive(false);
            go.transform.position = new Vector3(x, 0f, 0f);
            go.AddComponent<PlayerInputReader>();
            var c = go.AddComponent<OriMovementController>();
            var combat = go.AddComponent<PlayerCombat>();
            go.AddComponent<PlayerHealth>();
            go.AddComponent<PlayerInventory>();
            go.SetActive(true);
            c.Configure(_move, World);
            combat.Configure(_combat);
            _spawned.Add(go);
            return combat;
        }

        EnemyController Enemy(float x)
        {
            var go = new GameObject("Enemy_Test");
            go.transform.position = new Vector3(x, 0f, 0f);
            go.AddComponent<CombatTarget>();
            var e = go.AddComponent<EnemyController>();
            e.Configure(_def, _combat, World);
            _spawned.Add(go);
            return e;
        }

        static IEnumerator WaitFor(System.Func<bool> condition, float timeout)
        {
            float t = 0f;
            while (!condition() && t < timeout)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Enemy_TelegraphsBeforeTheHitLands()
        {
            var son = Player(0f).GetComponent<PlayerHealth>();
            var e = Enemy(2f);
            yield return WaitFor(() => e.State == EnemyState.Telegraph, 1f);
            Assert.That(e.State, Is.EqualTo(EnemyState.Telegraph), "thấy SON trong tầm thì báo trước");
            float start = Time.time;
            float hp = son.Vitals.Hp;
            yield return WaitFor(() => son.Vitals.Hp < hp, 2f);
            Assert.That(son.Vitals.Hp, Is.EqualTo(hp - 10f).Within(1e-3f), "đòn trúng sau khi báo trước");
            Assert.That(Time.time - start, Is.GreaterThanOrEqualTo(0.45f), "có ít nhất ~0.5 s để né");
            Assert.That(son.Invulnerable, Is.True, "bất tử ngắn sau khi trúng");
        }

        [UnityTest]
        public IEnumerator Stun_CancelsATelegraphedAttack()
        {
            var son = Player(0f).GetComponent<PlayerHealth>();
            var e = Enemy(2f);
            yield return WaitFor(() => e.State == EnemyState.Telegraph, 1f);
            e.Target.ApplyStun(1.2f);
            yield return null;
            Assert.That(e.State, Is.EqualTo(EnemyState.Stunned));
            yield return new WaitForSeconds(0.9f);
            Assert.That(son.Vitals.Hp, Is.EqualTo(son.Vitals.MaxHp), "choáng thì không ra đòn");
        }

        [UnityTest]
        public IEnumerator Hit_FlinchesWhileChasingButNotDuringTelegraph()
        {
            Player(0f);
            var e = Enemy(6f); // ngoài tầm đánh: đuổi
            yield return WaitFor(() => e.State == EnemyState.Chase, 1f);
            e.Target.TakeHit(ElementType.Hoa, 1f, false);
            Assert.That(e.State, Is.EqualTo(EnemyState.Flinch));
            yield return WaitFor(() => e.State == EnemyState.Telegraph, 3f);
            Assert.That(e.State, Is.EqualTo(EnemyState.Telegraph));
            e.Target.TakeHit(ElementType.Hoa, 1f, false);
            Assert.That(e.State, Is.EqualTo(EnemyState.Telegraph), "đang báo trước thì đòn thường không cắt được");
        }

        void Wall(float x, float height)
        {
            var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
            w.transform.position = new Vector3(x, height * 0.5f, 0f);
            w.transform.localScale = new Vector3(1f, height, 4f);
            _spawned.Add(w);
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator Roamer_WandersFarFromWhereItWasPlaced()
        {
            _def.roams = true;
            _def.patrolSpeed = 6f;
            var e = Enemy(0f);
            float min = 0f, max = 0f;
            yield return WaitFor(() => { min = Mathf.Min(min, e.transform.position.x); max = Mathf.Max(max, e.transform.position.x); return max - min > 9f; }, 12f);
            Assert.That(max - min, Is.GreaterThan(9f), "không bị buộc vào chỗ đặt ban đầu");
        }

        [UnityTest]
        public IEnumerator Roamer_DoesNotSeeThroughWallsButHearsUpClose()
        {
            _def.roams = true;
            _def.hearRange = 3f;
            _def.patrolSpeed = 0f;
            Wall(5f, 12f);
            Player(0f);
            var e = Enemy(8.5f);
            yield return new WaitForSeconds(1f);
            Assert.That(e.State, Is.EqualTo(EnemyState.Patrol), "có tường chắn thì không thấy");
            _def.hearRange = 10f;
            yield return WaitFor(() => e.State != EnemyState.Patrol, 1f);
            Assert.That(e.State, Is.Not.EqualTo(EnemyState.Patrol), "ở gần thì nghe thấy");
        }

        [UnityTest]
        public IEnumerator Roamer_SearchesAfterLosingSon()
        {
            _def.roams = true;
            _def.loseTime = 0.3f;
            _def.hearRange = 2f;
            _def.moveSpeed = 1f;
            var son = Player(0f);
            var e = Enemy(6f);
            yield return WaitFor(() => e.State == EnemyState.Chase, 2f);
            Assert.That(e.State, Is.EqualTo(EnemyState.Chase), "thấy SON thì đuổi");
            Wall(3f, 12f);
            yield return WaitFor(() => e.State == EnemyState.Search, 3f);
            Assert.That(e.State, Is.EqualTo(EnemyState.Search), "mất dấu thì đi tìm");
            Assert.That(son, Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator Player_IsInvulnerableBrieflyAfterAHit()
        {
            var son = Player(0f).GetComponent<PlayerHealth>();
            yield return null;
            Assert.That(son.TakeHit(10f, ElementType.Kim, new Vector2(2f, 1f)), Is.True);
            Assert.That(son.TakeHit(10f, ElementType.Kim, new Vector2(2f, 1f)), Is.False, "đang bất tử");
            Assert.That(son.Vitals.Hp, Is.EqualTo(90f).Within(1e-3f));
            yield return new WaitForSeconds(_combat.hurtInvulnerability + 0.1f);
            Assert.That(son.TakeHit(10f, ElementType.Kim, new Vector2(2f, 1f)), Is.True, "hết bất tử thì trúng lại");
        }

        [UnityTest]
        public IEnumerator Player_FallingOutLosesHpAndReturnsToSafeGround()
        {
            var son = Player(0f).GetComponent<PlayerHealth>();
            yield return null;
            son.FallOut(new Vector2(-3f, 0f));
            Assert.That(son.Vitals.Hp, Is.EqualTo(son.Vitals.MaxHp * (1f - _combat.fallDamagePercent)).Within(1e-3f));
            Assert.That(son.transform.position.x, Is.EqualTo(-3f).Within(1e-3f));
        }

        [UnityTest]
        public IEnumerator Player_DiesThenRespawnsAtShrineAndEnemiesReset()
        {
            var son = Player(0f).GetComponent<PlayerHealth>();
            var e = Enemy(8f);
            var shrineGo = new GameObject("Shrine");
            shrineGo.transform.position = new Vector3(-10f, 0f, 0f);
            var shrine = shrineGo.AddComponent<BloomShrine>();
            _spawned.Add(shrineGo);
            yield return null;
            shrine.Activate(son);
            Assert.That(BloomShrine.Current, Is.SameAs(shrine));

            e.Target.TakeTrueDamage(50f, FeedKind.Damage);
            e.Target.Knockback(3f, 1);
            son.Kill();
            Assert.That(son.IsDead, Is.True);
            Assert.That(son.GetComponent<PlayerCombat>().enabled, Is.False, "ngã xuống thì không đánh được");
            yield return new WaitForSeconds(_combat.deathDelay + 0.15f);
            Assert.That(son.IsDead, Is.False);
            Assert.That(son.Vitals.Hp, Is.EqualTo(son.Vitals.MaxHp));
            Assert.That(son.transform.position.x, Is.EqualTo(-10f).Within(0.3f), "hồi sinh ở Đài Hoa Nhụy");
            Assert.That(e.Target.Armor.Hp, Is.EqualTo(_def.maxHp), "quái đầy máu lại");
            Assert.That(e.transform.position.x, Is.EqualTo(8f).Within(0.05f), "quái về chỗ cũ");
        }

        [UnityTest]
        public IEnumerator Enemy_DropsFixedOreThatSonCollects()
        {
            var combat = Player(0f);
            var e = Enemy(2.5f);
            yield return null;
            e.Target.TakeTrueDamage(_def.maxHp, FeedKind.Damage);
            yield return null;
            Assert.That(e.State, Is.EqualTo(EnemyState.Dead));
            Assert.That(ResourcePickup.LiveCount, Is.EqualTo(2), "rơi đúng 2 viên");
            var inv = combat.GetComponent<PlayerInventory>();
            yield return WaitFor(() => inv.Count(_ore) == 2, 3f);
            Assert.That(inv.Count(_ore), Is.EqualTo(2), "tự bay về SON và vào túi");
            Assert.That(ResourcePickup.LiveCount, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator AntiFrustration_LockBlinksWhenCounterElementIsLocked()
        {
            var p = Player(0f);
            var t = new GameObject("Kim").AddComponent<CombatTarget>();
            t.transform.position = new Vector3(1.6f, 0f, 0f);
            t.Configure(_combat, ElementType.Kim, 60f, 150f);
            _spawned.Add(t.gameObject);
            yield return null;
            p.Stance.SetUnlocked(Elements.AllMask & ~Elements.Bit(ElementType.Hoa));
            p.Stance.Select(ElementType.Moc);
            Assert.That(p.Attack(), Is.EqualTo(1));
            Assert.That(t.LockHint, Is.EqualTo(ElementType.Hoa), "chưa có Hỏa: ổ khóa màu Hỏa");

            p.Stance.SetUnlocked(Elements.AllMask);
            t.Revive();
            yield return new WaitForSeconds(0.4f);
            Assert.That(p.Attack(), Is.EqualTo(1));
            Assert.That(t.LockHint, Is.EqualTo(ElementType.None), "đã có Hỏa: không hiện");
        }
    }
}
