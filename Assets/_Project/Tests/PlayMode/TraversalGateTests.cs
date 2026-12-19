using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SON.Combat;
using SON.Core;
using SON.Enemies;
using SON.Player;
using SON.Progression;
using SON.Traversal;
using UnityEngine;
using UnityEngine.TestTools;

namespace SON.Tests
{
    /// <summary>GĐ3 tuần 1 (P3-01..03, P3-07): cổng nguyên tố, Đập Đất phá sàn nứt, Cột Hổ Phách, đu dây leo, nhận kỹ năng.</summary>
    public class TraversalGateTests
    {
        const int World = 1;
        readonly List<Object> _spawned = new List<Object>();
        CombatTuningSO _combat;
        MovementTuningSO _move;
        TraversalAbilitySO _settings;

        sealed class Scripted : IMotorInputSource
        {
            public System.Func<int, MotorInput> Fn;
            public int Step;
            public MotorInput ConsumeFixedInput() => Fn != null ? Fn(Step++) : MotorInput.None;
        }

        [SetUp]
        public void SetUp()
        {
            _combat = ScriptableObject.CreateInstance<CombatTuningSO>();
            _combat.baseCritChance = 0f;
            _move = ScriptableObject.CreateInstance<MovementTuningSO>();
            _settings = ScriptableObject.CreateInstance<TraversalAbilitySO>();
            _spawned.Add(_combat);
            _spawned.Add(_move);
            _spawned.Add(_settings);
        }

        [TearDown]
        public void TearDown()
        {
            ResourcePickup.ClearAll();
            foreach (var o in _spawned) if (o != null) Object.Destroy(o);
            _spawned.Clear();
            TimeScaleService.Reset();
        }

        GameObject Block(Vector3 center, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.position = center;
            go.transform.localScale = size;
            _spawned.Add(go);
            Physics.SyncTransforms();
            return go;
        }

        ElementGate Gate(GateKey key, ElementType e, Vector2 bottomCenter, Vector2 size)
        {
            var go = new GameObject("Gate_Test");
            go.transform.position = bottomCenter;
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, size.y * 0.5f, 0f);
            col.size = new Vector3(size.x, size.y, 4f);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = col.center;
            body.transform.localScale = col.size;
            Physics.SyncTransforms();
            var g = go.AddComponent<ElementGate>();
            g.Configure(key, e, "mở", null, null);
            _spawned.Add(go);
            return g;
        }

        (OriMovementController c, PlayerAbilities a, TraversalAbilities t, Scripted input) Player(Vector2 feet)
        {
            var go = new GameObject("SON_Test");
            go.SetActive(false);
            go.transform.position = feet;
            go.AddComponent<PlayerInputReader>();
            var c = go.AddComponent<OriMovementController>();
            var combat = go.AddComponent<PlayerCombat>();
            go.AddComponent<PlayerHealth>();
            go.AddComponent<PlayerInventory>();
            var a = go.AddComponent<PlayerAbilities>();
            var t = go.AddComponent<TraversalAbilities>();
            go.SetActive(true);
            c.Configure(_move, World);
            combat.Configure(_combat);
            t.Configure(_settings);
            a.Apply();
            var input = new Scripted();
            c.SetInputSource(input);
            _spawned.Add(go);
            _spawned.Add(t.Pillar != null ? t.Pillar.gameObject : null);
            return (c, a, t, input);
        }

        static IEnumerator Fixed(int steps)
        {
            for (int i = 0; i < steps; i++) yield return new WaitForFixedUpdate();
        }

        // ---------- Cổng nguyên tố ----------

        [UnityTest]
        public IEnumerator ElementGate_OpensOnlyForItsElementAndResets()
        {
            var g = Gate(GateKey.ElementStrike, ElementType.Hoa, new Vector2(3f, 0f), new Vector2(1f, 4f));
            var col = g.GetComponent<Collider>();
            var area = new Rect(2f, 0.5f, 2f, 2f);
            yield return null;

            Assert.That(ElementGate.Strike(area, ElementType.Kim), Is.EqualTo(0));
            Assert.That(g.IsOpen, Is.False, "sai hệ thì chốt thép đứng yên");
            Assert.That(col.enabled, Is.True);
            Assert.That(ElementGate.Slam(area), Is.EqualTo(0), "Đập Đất không mở cổng đánh hệ");

            Assert.That(ElementGate.Strike(area, ElementType.Hoa), Is.EqualTo(1));
            Assert.That(g.IsOpen, Is.True);
            Assert.That(col.enabled, Is.False, "mở thì hết chặn đường");

            g.ResetGate();
            Assert.That(g.IsOpen, Is.False);
            Assert.That(col.enabled, Is.True);
        }

        [UnityTest]
        public IEnumerator ElementGate_PlayerAttackWithRightElementOpensIt()
        {
            Block(new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 4f));
            var g = Gate(GateKey.ElementStrike, ElementType.Kim, new Vector2(1.6f, 0f), new Vector2(1f, 6f));
            var p = Player(new Vector2(0f, 0f));
            var combat = p.c.GetComponent<PlayerCombat>();
            yield return Fixed(3);

            combat.Stance.Select(ElementType.Hoa);
            combat.Attack();
            Assert.That(g.IsOpen, Is.False, "đòn Hỏa không cắt rào dây leo");
            yield return new WaitForSeconds(0.6f);
            combat.Stance.Select(ElementType.Kim);
            combat.Attack();
            Assert.That(g.IsOpen, Is.True, "đòn Kim cắt rào dây leo");
        }

        // ---------- Đập Đất Địa Chấn ----------

        [UnityTest]
        public IEnumerator SeismicSlam_BreaksCrackedFloorAndDivesToTheFloorBelow()
        {
            Block(new Vector3(0f, -10.5f, 0f), new Vector3(40f, 1f, 4f));         // tầng dưới, mặt y = -10
            var floor = Gate(GateKey.SeismicSlam, ElementType.Tho, new Vector2(0f, -1f), new Vector2(8f, 1f)); // sàn nứt, mặt y = 0
            var p = Player(new Vector2(0f, 6f));
            p.input.Fn = i => i == 20 ? new MotorInput { MoveY = -1f, DashPressed = true } : new MotorInput { MoveY = -1f };
            yield return Fixed(120);

            Assert.That(p.t.SlamCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(floor.IsOpen, Is.True, "Đập Đất phá sàn nứt");
            Assert.That(p.c.transform.position.y, Is.EqualTo(-10f).Within(0.1f), "lao tiếp xuống tầng dưới");
            Assert.That(p.c.Motor.Grounded, Is.True);
        }

        [UnityTest]
        public IEnumerator SeismicSlam_Locked_CrackedFloorHolds()
        {
            Block(new Vector3(0f, -10.5f, 0f), new Vector3(40f, 1f, 4f));
            // sàn rộng: chưa có Đập Đất thì giữ xuống + Dash là lướt ngang 9 u, vẫn còn trên sàn
            var floor = Gate(GateKey.SeismicSlam, ElementType.Tho, new Vector2(0f, -1f), new Vector2(30f, 1f));
            var p = Player(new Vector2(0f, 6f));
            p.a.Set.Revoke(Ability.SeismicSlam);
            p.input.Fn = i => i == 20 ? new MotorInput { MoveY = -1f, DashPressed = true } : new MotorInput { MoveY = -1f };
            yield return Fixed(120);

            Assert.That(p.t.SlamCount, Is.EqualTo(0));
            Assert.That(floor.IsOpen, Is.False, "chưa có Đập Đất thì sàn nứt đứng vững");
            Assert.That(p.c.transform.position.y, Is.EqualTo(0f).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator SeismicSlam_StunsNearbyEliteAndBreaksItsShell()
        {
            Block(new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 4f));
            var d = ScriptableObject.CreateInstance<EnemyDefinitionSO>();
            d.element = ElementType.Kim;
            d.maxArmor = 150f;
            d.maxHp = 200f;
            d.patrolRadius = 0f;
            d.contactDamage = 0f;
            d.moveSpeed = 0f;
            d.flinchTime = 0f;
            d.frontShell = true;
            d.attacks = System.Array.Empty<EnemyAttackSpec>();
            _spawned.Add(d);
            var eg = new GameObject("Elite_Test");
            eg.transform.position = new Vector3(2f, 0f, 0f);
            eg.AddComponent<CombatTarget>();
            var e = eg.AddComponent<EnemyController>();
            e.Configure(d, _combat, World);
            var shell = eg.AddComponent<EnemyShell>();
            _spawned.Add(eg);

            var p = Player(new Vector2(0f, 6f));
            p.input.Fn = i => i == 10 ? new MotorInput { MoveY = -1f, DashPressed = true } : MotorInput.None;
            yield return Fixed(90);

            Assert.That(p.t.LastSlamHits, Is.GreaterThanOrEqualTo(1), "sóng chấn trúng Tinh Anh");
            Assert.That(shell.Intact, Is.False, "Đập Đất làm vỡ vỏ chắn mặt đất");
            Assert.That(e.Target.Armor.Armor, Is.LessThan(150f), "sóng đất đi dưới vỏ");
        }

        // ---------- Cột Hổ Phách ----------

        [UnityTest]
        public IEnumerator AmberPillar_RisesUnderSonWhoEndsStandingOnTop()
        {
            Block(new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 4f));
            var p = Player(new Vector2(0f, 0f));
            p.input.Fn = i => i == 10 ? new MotorInput { MoveY = -1f, DashPressed = true } : MotorInput.None;
            yield return Fixed(100);

            Assert.That(p.t.Pillar.Active, Is.True);
            Assert.That(p.t.Pillar.Height, Is.EqualTo(_settings.pillarHeight).Within(0.01f));
            Assert.That(p.c.transform.position.y, Is.EqualTo(_settings.pillarHeight).Within(0.1f), "SON đứng trên đỉnh cột");
            Assert.That(p.c.Motor.Grounded, Is.True);

            yield return new WaitForSeconds(_settings.pillarLifetime + _settings.pillarSinkTime + 0.3f);
            Assert.That(p.t.Pillar.Active, Is.False, "hết giờ thì cột lún");
            Assert.That(p.c.transform.position.y, Is.EqualTo(0f).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator AmberPillar_LowCeilingLimitsHeight()
        {
            Block(new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 4f));
            Block(new Vector3(0f, 7.5f, 0f), new Vector3(40f, 1f, 4f)); // trần y = 7
            var p = Player(new Vector2(0f, 0f));
            p.input.Fn = i => i == 10 ? new MotorInput { MoveY = -1f, DashPressed = true } : MotorInput.None;
            yield return Fixed(80);
            Assert.That(p.t.Pillar.Active, Is.True);
            Assert.That(p.t.Pillar.Height, Is.LessThanOrEqualTo(7f - _move.colliderSize.y - 0.3f), "cột thấp đi để SON không kẹt trần");
        }

        // ---------- Móc Dây Leo ----------

        [UnityTest]
        public IEnumerator VineGrapple_LatchesToBudAndRopeHolds()
        {
            var bud = new GameObject("Bud_Test");
            bud.transform.position = new Vector3(5f, 12f, 0f);
            bud.AddComponent<GrappleAnchor>();
            _spawned.Add(bud);
            var p = Player(new Vector2(0f, 6f));
            p.input.Fn = i => new MotorInput { BashPressed = i == 2, BashHeld = i >= 2 && i < 150 };
            yield return Fixed(10);
            Assert.That(p.c.Motor.IsGrappling, Is.True);

            float worst = 0f, maxX = 0f;
            for (int i = 0; i < 120; i++)
            {
                yield return new WaitForFixedUpdate();
                Vector2 c = (Vector2)p.c.transform.position + Vector2.up * (_move.colliderSize.y * 0.5f);
                worst = Mathf.Max(worst, (c - (Vector2)bud.transform.position).magnitude - p.c.Motor.RopeLength);
                maxX = Mathf.Max(maxX, p.c.transform.position.x);
            }
            Assert.That(worst, Is.LessThan(0.05f));
            Assert.That(maxX, Is.GreaterThan(8f), "đu sang bên kia nụ hoa");
            yield return Fixed(40);
            Assert.That(p.c.Motor.IsGrappling, Is.False, "thả nút thì buông dây");
        }

        // ---------- Nhận kỹ năng / bộ kỹ năng của phòng ----------

        [UnityTest]
        public IEnumerator Loadout_LocksAbilitiesAndPickupUnlocksThem()
        {
            var p = Player(new Vector2(0f, 0f));
            var loadout = ScriptableObject.CreateInstance<AbilityLoadoutSO>();
            loadout.abilities = Ability.Dash;
            loadout.elements = new[] { ElementType.Hoa };
            _spawned.Add(loadout);
            var room = new GameObject("Loadout_Test").AddComponent<SceneAbilityLoadout>();
            room.Configure(loadout);
            _spawned.Add(room.gameObject);
            yield return null;
            yield return null;

            var m = p.c.Motor;
            var stance = p.c.GetComponent<PlayerCombat>().Stance;
            Assert.That(m.AirJumpLimit, Is.EqualTo(0));
            Assert.That(m.WallClingEnabled, Is.False);
            Assert.That(m.SlamEnabled || m.PillarEnabled, Is.False);
            Assert.That(p.c.Grapple.Enabled, Is.False);
            Assert.That(stance.IsUnlocked(ElementType.Kim), Is.False, "chưa có Nguyên Tố Kim");
            Assert.That(stance.IsUnlocked(ElementType.Hoa), Is.True);

            var pick = new GameObject("Pickup_Test");
            pick.transform.position = p.c.transform.position + Vector3.up * 1.6f;
            pick.AddComponent<AbilityPickup>().Configure(Ability.WallCling, ElementType.Kim, "Kim", null, null);
            _spawned.Add(pick);
            yield return null;
            yield return null;
            Assert.That(pick.GetComponent<AbilityPickup>().Taken, Is.True);
            Assert.That(m.WallClingEnabled, Is.True, "nhận Bám Tường");
            Assert.That(stance.IsUnlocked(ElementType.Kim), Is.True, "nhận Nguyên Tố Kim");

            room.ResetRoom(false);
            Assert.That(m.WallClingEnabled, Is.False, "F5: khóa lại");
            Assert.That(pick.GetComponent<AbilityPickup>().Taken, Is.False);
        }
    }
}
