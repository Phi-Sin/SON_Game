using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SON.Combat;
using SON.Core;
using SON.Enemies;
using SON.Player;
using SON.Progression;
using UnityEngine;
using UnityEngine.TestTools;

namespace SON.Tests
{
    /// <summary>GĐ2 tuần 4: vỏ Tinh Anh, quái Đột Biến đổi hệ, Boss 3 phase (ngưỡng, miễn nhiễm, địa hình, cuồng nộ, cửa sổ Bash).</summary>
    public class EliteBossTests
    {
        const int World = 1;
        readonly List<Object> _spawned = new List<Object>();
        CombatTuningSO _combat;
        MovementTuningSO _move;

        [SetUp]
        public void SetUp()
        {
            _combat = ScriptableObject.CreateInstance<CombatTuningSO>();
            _combat.baseCritChance = 0f;
            _combat.deathDelay = 0.3f;
            _move = ScriptableObject.CreateInstance<MovementTuningSO>();
            _spawned.Add(_combat);
            _spawned.Add(_move);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(120f, 1f, 4f);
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

        EnemyDefinitionSO Def(float armor = 60f, float hp = 120f)
        {
            var d = ScriptableObject.CreateInstance<EnemyDefinitionSO>();
            d.element = ElementType.Kim;
            d.maxArmor = armor;
            d.maxHp = hp;
            d.patrolRadius = 0f;
            d.contactDamage = 0f;
            d.moveSpeed = 0f;
            d.flinchTime = 0f;
            d.attacks = System.Array.Empty<EnemyAttackSpec>();
            _spawned.Add(d);
            return d;
        }

        PlayerHealth Player(float x)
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
            return go.GetComponent<PlayerHealth>();
        }

        EnemyController Enemy(EnemyDefinitionSO d, float x)
        {
            var go = new GameObject("Enemy_Test");
            go.transform.position = new Vector3(x, 0f, 0f);
            go.AddComponent<CombatTarget>();
            var e = go.AddComponent<EnemyController>();
            e.Configure(d, _combat, World);
            if (d.frontShell) go.AddComponent<EnemyShell>();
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

        // ---------- Tinh Anh ----------

        [UnityTest]
        public IEnumerator EliteShell_BlocksFrontHitsButNotHitsFromBehind()
        {
            Player(0f);
            var d = Def(150f, 200f);
            d.frontShell = true;
            var e = Enemy(d, 3f); // mặt quay trái, về phía SON
            yield return WaitFor(() => e.State == EnemyState.Chase, 1f);
            float armor = e.Target.Armor.Armor;
            HitReport front = e.Target.TakeHit(ElementType.Hoa, 10f, false, 1f, -1);
            Assert.That(front.Blocked, Is.True, "đòn từ phía trước bị vỏ chặn");
            Assert.That(e.Target.Armor.Armor, Is.EqualTo(armor), "bị chặn thì giáp không mất");
            HitReport back = e.Target.TakeHit(ElementType.Hoa, 10f, false, 1f, 1);
            Assert.That(back.Blocked, Is.False, "đánh sau lưng thì trúng");
            Assert.That(e.Target.Armor.Armor, Is.LessThan(armor));
        }

        [UnityTest]
        public IEnumerator EliteShell_BreaksWhenStunnedAndLowersWhileAttacking()
        {
            Player(0f);
            var d = Def(150f, 200f);
            d.frontShell = true;
            d.shellBreakTime = 3f;
            d.attacks = new[]
            {
                new EnemyAttackSpec { displayName = "bash", kind = EnemyAttackKind.Swipe, triggerRange = 5f, telegraph = 0.5f, active = 0.2f, recovery = 0.5f, damage = 5f, reach = new Vector2(2f, 2f) },
            };
            var e = Enemy(d, 2.5f);
            var shell = e.GetComponent<EnemyShell>();
            yield return WaitFor(() => e.State == EnemyState.Telegraph, 1f);
            Assert.That(shell.Guarding, Is.False, "đang ra đòn thì vỏ hạ xuống: cửa sổ phản công");
            Assert.That(e.Target.TakeHit(ElementType.Hoa, 5f, false, 1f, -1).Blocked, Is.False);

            e.Target.ApplyStun(1f);
            yield return null;
            yield return null;
            Assert.That(shell.Intact, Is.False, "Choáng (Địa Chấn) làm vỡ vỏ");
            yield return WaitFor(() => !e.Target.IsStunned, 2f);
            Assert.That(shell.Intact, Is.False, "vỏ còn vỡ sau khi hết choáng");
            Assert.That(e.Target.TakeHit(ElementType.Hoa, 5f, false, 1f, -1).Blocked, Is.False);
        }

        // ---------- Đột Biến ----------

        [UnityTest]
        public IEnumerator Mutant_ShiftsElementAfterAOneSecondWarning()
        {
            Player(0f);
            var d = Def();
            d.secondElement = ElementType.Moc;
            d.shiftInterval = 0.4f;
            d.shiftTime = 1f;
            var e = Enemy(d, 4f);
            yield return WaitFor(() => e.State == EnemyState.Shift, 2f);
            Assert.That(e.State, Is.EqualTo(EnemyState.Shift));
            Assert.That(e.Target.Element, Is.EqualTo(ElementType.Kim), "lúc báo trước vẫn là hệ cũ");
            Assert.That(e.NextElement, Is.EqualTo(ElementType.Moc));
            float start = Time.time;
            yield return WaitFor(() => e.Target.Element == ElementType.Moc, 2f);
            Assert.That(e.Target.Element, Is.EqualTo(ElementType.Moc));
            Assert.That(Time.time - start, Is.GreaterThanOrEqualTo(0.9f), "đổi màu ~1.0 s rồi mới đổi hệ");
            Assert.That(e.NextElement, Is.EqualTo(ElementType.Kim), "lần sau đổi ngược lại");
        }

        // ---------- Boss ----------

        BossPhaseSO Phases()
        {
            var p = ScriptableObject.CreateInstance<BossPhaseSO>();
            p.transitionTime = 0.4f;
            p.hazardInterval = 0.5f;
            p.enrageHazardInterval = 0.5f;
            p.hazardWarn = 0.2f;
            p.hazardActive = 0.2f;
            p.counterWindow = 2f;
            _spawned.Add(p);
            return p;
        }

        BossPhaseController Boss(BossPhaseSO p, float x, out BossTerrainShift platform, out BossArenaHazard hazard, out BashTarget core)
        {
            var d = Def(100f, 1000f);
            d.aggroRange = 40f;
            d.aggroHeight = 10f;
            d.leashRange = 100f;
            d.attackCooldown = 0.2f;
            d.attacks = new[]
            {
                new EnemyAttackSpec
                {
                    displayName = "slam", kind = EnemyAttackKind.Slam, triggerRange = 30f, telegraph = 0.5f, active = 0.4f, recovery = 0.4f,
                    damage = 5f, reach = new Vector2(4f, 2f), lungeDistance = 2f, leapHeight = 2f, minPhase = 2,
                },
            };
            var plat = new GameObject("Platform");
            plat.transform.position = new Vector3(0f, 4f, 0f);
            platform = plat.AddComponent<BossTerrainShift>();
            var hz = new GameObject("Hazard");
            hz.transform.position = new Vector3(30f, 0f, 0f);
            hazard = hz.AddComponent<BossArenaHazard>();
            var coreGo = new GameObject("Core");
            core = coreGo.AddComponent<BashTarget>();
            coreGo.SetActive(false);
            _spawned.AddRange(new Object[] { plat, hz, coreGo });

            var e = Enemy(d, x);
            var boss = e.gameObject.AddComponent<BossPhaseController>();
            boss.Configure(p, new[] { hazard }, new[] { platform }, core);
            return boss;
        }

        [UnityTest]
        public IEnumerator Boss_CannotSkipAPhaseAndIsInvulnerableWhileTransitioning()
        {
            Player(-6f);
            var p = Phases();
            var boss = Boss(p, 0f, out var platform, out var hazard, out _);
            yield return null;
            var t = boss.Target;
            Assert.That(platform.Deployed, Is.False, "bục ẩn ở phase 1");
            t.TakeTrueDamage(5000f, FeedKind.Damage);
            Assert.That(t.Armor.Hp, Is.EqualTo(650f).Within(0.01f), "một đòn không nhảy qua ngưỡng 65%");
            yield return null;
            Assert.That(boss.Phase, Is.EqualTo(2));
            Assert.That(boss.InTransition, Is.True);
            Assert.That(t.TakeHit(ElementType.Hoa, 50f, false, 1f, 0).Blocked, Is.True, "chuyển phase: miễn nhiễm");
            Assert.That(t.Armor.Armor, Is.EqualTo(t.Armor.MaxArmor), "giáp mọc đầy");
            Assert.That(platform.Deployed, Is.True, "phase 2: địa hình đổi");
            yield return WaitFor(() => !boss.InTransition, 1f);
            Assert.That(t.TakeHit(ElementType.Hoa, 10f, false, 1f, 0).Blocked, Is.False);
            yield return WaitFor(() => hazard.State != BossArenaHazard.Phase.Idle, 2f);
            Assert.That(hazard.State, Is.Not.EqualTo(BossArenaHazard.Phase.Idle), "phase 2: gai sàn trồi theo đợt");
        }

        [UnityTest]
        public IEnumerator Boss_Phase3EnragesAndSlamOpensABashFinisherWindow()
        {
            Player(-8f);
            var p = Phases();
            var boss = Boss(p, 0f, out _, out _, out var core);
            yield return null;
            var t = boss.Target;
            t.TakeTrueDamage(5000f, FeedKind.Damage);
            yield return WaitFor(() => boss.Phase == 2 && !boss.InTransition, 2f);
            t.TakeTrueDamage(5000f, FeedKind.Damage);
            Assert.That(t.Armor.Hp, Is.EqualTo(300f).Within(0.01f), "dừng ở ngưỡng 30%");
            yield return WaitFor(() => boss.Phase == 3 && !boss.InTransition, 2f);
            Assert.That(boss.Controller.SpeedScale, Is.EqualTo(p.enrageSpeed));
            Assert.That(boss.Controller.TelegraphScale, Is.EqualTo(p.enrageTelegraph));

            yield return WaitFor(() => boss.CounterOpen, 5f);
            Assert.That(boss.CounterOpen, Is.True, "phase 3: Đập xong thì kiệt sức, mở cửa sổ phản công");
            Assert.That(t.IsStunned, Is.True);
            Assert.That(core.gameObject.activeSelf, Is.True, "lõi lộ ra để Tidal Bash");
            float hp = t.Armor.Hp;
            core.OnBashed(Vector2.up);
            Assert.That(t.Armor.Hp, Is.EqualTo(hp - t.Armor.MaxHp * p.finisherPercent).Within(0.5f), "Bash vào lõi: kết liễu");
            Assert.That(boss.CounterOpen, Is.False);
            Assert.That(core.gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator Boss_ResetsToPhaseOneWhenSonRespawns()
        {
            Player(-8f);
            var boss = Boss(Phases(), 0f, out var platform, out _, out _);
            yield return null;
            boss.Target.TakeTrueDamage(5000f, FeedKind.Damage);
            yield return WaitFor(() => boss.Phase == 2, 1f);
            EnemyController.ResetAll();
            yield return null;
            Assert.That(boss.Phase, Is.EqualTo(1));
            Assert.That(boss.Target.Armor.Hp, Is.EqualTo(1000f));
            Assert.That(boss.Target.Armor.HpFloor, Is.EqualTo(650f).Within(0.01f));
            Assert.That(platform.Deployed, Is.False, "địa hình về như cũ");
            Assert.That(boss.Target.Invulnerable, Is.False);
        }
    }
}
