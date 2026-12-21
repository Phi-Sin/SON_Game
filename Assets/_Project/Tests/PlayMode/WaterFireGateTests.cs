using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SON.Combat;
using SON.Core;
using SON.Player;
using SON.Progression;
using SON.Traversal;
using UnityEngine;
using UnityEngine.TestTools;

namespace SON.Tests
{
    /// <summary>GĐ3 tuần 2 (P3-04..05, P3-07): nước, dung nham, luồng khí nóng, Chân Hỏa, Tidal Bash vào quái choáng.</summary>
    public class WaterFireGateTests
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

        T Volume<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            _spawned.Add(go);
            return go.AddComponent<T>();
        }

        static IEnumerator Fixed(int steps)
        {
            for (int i = 0; i < steps; i++) yield return new WaitForFixedUpdate();
        }

        float CenterY(OriMovementController c) => c.transform.position.y + _move.colliderSize.y * 0.5f;

        // ---------- Nước ----------

        [UnityTest]
        public IEnumerator Water_WithoutDiveFloats_WithDiveSwimsToTheBottom()
        {
            Block(new Vector3(0f, -10.5f, 0f), new Vector3(40f, 1f, 4f));               // đáy hồ y = -10
            Volume<WaterVolume>("Water").Configure(new Rect(-20f, -10f, 40f, 10f), Vector2.zero);
            var p = Player(new Vector2(0f, 3f));
            p.a.Set.Revoke(Ability.HydroDash);
            p.input.Fn = i => new MotorInput { MoveY = -1f };
            yield return Fixed(150);
            Assert.That(p.c.Motor.IsSwimming, Is.True);
            Assert.That(CenterY(p.c), Is.EqualTo(-_move.floatDepth).Within(0.15f), "chưa có Lặn Sâu: nổi trên mặt nước");

            p.a.Set.Grant(Ability.HydroDash, 0);
            yield return Fixed(150);
            Assert.That(p.c.transform.position.y, Is.EqualTo(-10f).Within(0.15f), "có Lặn Sâu: bơi xuống tận đáy");
        }

        [UnityTest]
        public IEnumerator Water_HydroDashUpOutOfThePool_LandsOnTheHighBank()
        {
            Block(new Vector3(0f, -10.5f, 0f), new Vector3(20f, 1f, 4f));
            Block(new Vector3(16f, 1f, 0f), new Vector3(12f, 2f, 4f));                    // bờ cao, mặt y = 2
            Volume<WaterVolume>("Water").Configure(new Rect(-10f, -10f, 20f, 10f), Vector2.zero);
            var p = Player(new Vector2(7.5f, -4f));
            p.input.Fn = i => i == 30 ? new MotorInput { MoveY = 1f, DashPressed = true }
                            : i > 40 ? new MotorInput { MoveX = 1f } : MotorInput.None;
            yield return Fixed(120);
            Assert.That(p.c.Motor.IsSwimming, Is.False);
            Assert.That(p.c.transform.position.y, Is.EqualTo(2f).Within(0.1f), "lướt nước vọt lên bờ cao");
        }

        // ---------- Dung nham ----------

        [UnityTest]
        public IEnumerator Lava_BurnsAndSendsSonBack_ThuyStrikeMakesACrustToStandOn()
        {
            Block(new Vector3(-6f, -0.5f, 0f), new Vector3(12f, 1f, 4f));                 // bờ trái, mặt y = 0
            Block(new Vector3(6f, -2.5f, 0f), new Vector3(12f, 1f, 4f));                  // đáy hồ y = -2
            var lava = Volume<LavaPool>("Lava");
            lava.Configure(new Rect(0f, -2f, 12f, 2f), new Vector2(-3f, 0.2f), 0, null, null);
            var p = Player(new Vector2(6f, 2f));
            yield return Fixed(60);
            Assert.That(lava.Burns, Is.GreaterThanOrEqualTo(1), "rơi vào dung nham thì bỏng");
            Assert.That(p.c.transform.position.x, Is.EqualTo(-3f).Within(0.3f), "về bờ");

            Assert.That(LavaPool.Strike(new Rect(4f, 0f, 3f, 2f), ElementType.Hoa), Is.EqualTo(0), "đòn Hỏa không làm nguội");
            Assert.That(LavaPool.Strike(new Rect(4f, 0f, 3f, 2f), ElementType.Thuy), Is.EqualTo(1));
            yield return Fixed(2);
            Assert.That(lava.ActiveCrusts, Is.EqualTo(1));
            int burns = lava.Burns;
            p.c.Teleport(new Vector2(5.5f, 1.5f));
            yield return Fixed(40);
            Assert.That(lava.Burns, Is.EqualTo(burns), "đứng trên đá nguội không bỏng");
            Assert.That(p.c.Motor.Grounded, Is.True);
            Assert.That(p.c.transform.position.y, Is.EqualTo(0.1f).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator Lava_ThuyAttackFromTheBankCoolsIt()
        {
            Block(new Vector3(-6f, -0.5f, 0f), new Vector3(12f, 1f, 4f));
            Block(new Vector3(6f, -2.5f, 0f), new Vector3(12f, 1f, 4f));
            var lava = Volume<LavaPool>("Lava");
            lava.Configure(new Rect(0f, -2f, 12f, 2f), new Vector2(-3f, 0.2f), 0, null, null);
            var p = Player(new Vector2(-0.8f, 0f));
            var combat = p.c.GetComponent<PlayerCombat>();
            yield return Fixed(5);
            Assert.That(combat.Stance.Select(ElementType.Thuy), Is.True);
            combat.Attack();
            yield return Fixed(2);
            Assert.That(lava.ActiveCrusts, Is.EqualTo(1), "đánh Thủy từ bờ làm nguội mép dung nham");
        }

        // ---------- Hỏa ----------

        [UnityTest]
        public IEnumerator Glide_InUpdraft_RisesHigh_WithoutGlideFallsThrough()
        {
            Block(new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 4f));
            Volume<ThermalUpdraft>("Updraft").Configure(new Rect(-3f, 0f, 6f, 40f), 40f);
            var p = Player(new Vector2(0f, 8f));
            p.input.Fn = i => new MotorInput { GrabHeld = true };
            yield return Fixed(150);
            Assert.That(p.c.transform.position.y, Is.GreaterThan(25f), "lướt trong luồng khí nóng thì bay vút lên");
            Assert.That(p.c.Motor.IsGliding, Is.True);

            p.a.Set.Revoke(Ability.ThermalGlide);
            yield return Fixed(150);
            Assert.That(p.c.transform.position.y, Is.EqualTo(0f).Within(0.1f), "chưa có Lướt Khí Nóng thì rơi xuống");
        }

        [UnityTest]
        public IEnumerator SolarBurst_LaunchesUpAndOpensNearbyHoaGate()
        {
            Block(new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 4f));
            var gateGo = new GameObject("Gate_Hoa");
            gateGo.transform.position = new Vector3(2.2f, 5f, 0f);
            var col = gateGo.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.5f, 0f);
            col.size = new Vector3(1f, 3f, 4f);
            Physics.SyncTransforms();
            var gate = gateGo.AddComponent<ElementGate>();
            gate.Configure(GateKey.ElementStrike, ElementType.Hoa, "mở", null, null);
            _spawned.Add(gateGo);

            var p = Player(new Vector2(0f, 4f));
            float y0 = 0f;
            p.input.Fn = i => i == 8 ? new MotorInput { MoveY = 1f, DashPressed = true } : MotorInput.None;
            yield return Fixed(8);
            y0 = p.c.transform.position.y;
            yield return Fixed(40);
            Assert.That(p.t.SolarCount, Is.EqualTo(1));
            Assert.That(gate.IsOpen, Is.True, "sóng lửa Chân Hỏa mở cổng hệ Hỏa gần đó");
        }

        // ---------- Tidal Bash vào quái đang choáng ----------

        [UnityTest]
        public IEnumerator TidalBash_StunnedEnemyIsABashTarget_SonLaunchesAndEnemyIsKnockedBack()
        {
            Block(new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 4f));
            var t = new GameObject("Dummy").AddComponent<CombatTarget>();
            t.transform.position = new Vector3(2f, 0f, 0f);
            t.Configure(_combat, ElementType.Kim, 60f, 150f);
            _spawned.Add(t.gameObject);
            var p = Player(new Vector2(0f, 0f));
            yield return Fixed(3);

            Vector2 c = (Vector2)p.c.transform.position + Vector2.up * 1.6f;
            Assert.That(BashTarget.Query.TryFindNearest(c, _move.bashRadius, out _), Is.False, "quái chưa choáng thì không Bash được");

            t.ApplyStun(3f);
            Assert.That(BashTarget.Query.TryFindNearest(c, _move.bashRadius, out IBashTarget found), Is.True);
            Assert.That(ReferenceEquals(found, t), Is.True);

            // giữ Bash, chọn hướng lên-trái, thả
            p.input.Fn = i => i < 30 ? new MotorInput { BashPressed = i == 0, BashHeld = true, MoveX = -1f, MoveY = 1f } : MotorInput.None;
            bool launched = false;
            for (int i = 0; i < 40; i++)
            {
                yield return new WaitForFixedUpdate();
                launched |= p.c.Bash.LaunchedThisStep;
            }
            Assert.That(launched, Is.True, "SON phóng đi từ quái đang choáng");
            Assert.That(t.transform.position.x, Is.GreaterThan(2.5f), "quái bị hất ngược hướng phóng");
        }
    }
}
