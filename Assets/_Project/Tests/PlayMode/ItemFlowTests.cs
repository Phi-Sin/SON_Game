using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SON.Chapter;
using SON.Combat;
using SON.Core;
using SON.Player;
using SON.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SON.Tests
{
    /// <summary>P4-02 trong game thật: rèn, mặc giáp, khảm nguyên tố, thuốc, bẫy, dựng lại đền, màn chế tạo.</summary>
    public class ItemFlowTests
    {
        string _save;
        GameObject _dummy;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _save = Path.Combine(Application.temporaryCachePath, "son_test_items.json");
            if (File.Exists(_save)) File.Delete(_save);
            WorldState.PathOverride = _save;
            yield return SceneManager.LoadSceneAsync("PersistentCore", LoadSceneMode.Single);
            GameFlow.SkipCutscenes = true;
            yield return Wait(() => GameFlow.State == GameFlow.Mode.Title && ChapterUI.MenuOpen, "menu chờ");
            GameFlow.StartAt(GameFlow.TestStarts.First(t => t.Area == "DatHoang"));
            yield return null;
            yield return Wait(() => GameFlow.State == GameFlow.Mode.Playing && Area.Current != null && Area.Current.areaName == "DatHoang", "Đất Hoang");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_dummy != null) UnityEngine.Object.Destroy(_dummy);
            WorldState.PathOverride = null;
            GameFlow.SkipCutscenes = false;
            if (File.Exists(_save)) File.Delete(_save);
            foreach (ControlLock l in new[] { ControlLock.Transition, ControlLock.Cutscene, ControlLock.Menu, ControlLock.Dialogue }) PlayerControl.Set(l, false);
            TimeScaleService.Reset();
            Scene empty = SceneManager.CreateScene("Empty_" + Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s != empty && (s.name == "PersistentCore" || Realms.IsAreaScene(s.name))) yield return SceneManager.UnloadSceneAsync(s);
            }
        }

        static IEnumerator Wait(Func<bool> until, string what, float seconds = 15f)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!until())
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail("Chờ quá lâu: " + what);
                yield return null;
            }
        }

        static PlayerHealth Son => PlayerHealth.Current;
        static PlayerCombat Combat => Son.GetComponent<PlayerCombat>();
        static CraftingSO Craft => CraftingSO.Current;
        static void Give(in Recipe r)
        {
            if (r.keep != null) PlayerInventory.Current.Add(r.keep, 1);
            foreach (ItemCost c in r.costs) PlayerInventory.Current.Add(c.item, c.count);
        }
        static int Tool(ToolKind k) => Array.FindIndex(Craft.tools, t => t.kind == k);

        CombatTarget Dummy(float dx)
        {
            _dummy = new GameObject("Dummy");
            _dummy.transform.position = Son.transform.position + Vector3.right * dx;
            var t = _dummy.AddComponent<CombatTarget>();
            t.SetSize(new Vector2(1.2f, 2.4f));
            t.Configure(Combat.Tuning, ElementType.Moc, 0f, 5000f);
            return t;
        }

        /// <summary>P8-06: rèn Ấn Mộc hai lần; bậc 3 bị khóa tới khi hạ con hai màu, rồi chiêu rẻ hơn và hồi máu.</summary>
        [UnityTest]
        public IEnumerator SealsMakeSkillsCheaperThenHeal()
        {
            SON.Traversal.PlayerAbilities.Current.Set.Grant(SON.Traversal.Ability.None, Elements.Bit(ElementType.Moc));
            Assert.AreEqual(1, Loadout.SealTier(ElementType.Moc));
            Assert.AreEqual(0, Loadout.SealTier(ElementType.Thuy), "chưa chinh phục");
            Assert.IsFalse(Loadout.UpgradeSeal(ElementType.Moc), "túi trống");
            Give(Loadout.SealCost(ElementType.Moc));
            Assert.IsTrue(Loadout.UpgradeSeal(ElementType.Moc));
            Assert.AreEqual(80f, Combat.SkillCost(100f, ElementType.Moc), 0.01f);
            Assert.AreEqual(100f, Combat.SkillCost(100f, ElementType.Hoa), 0.01f);
            Give(Loadout.SealCost(ElementType.Moc));
            Assert.IsFalse(Loadout.UpgradeSeal(ElementType.Moc), "chưa hạ con hai màu");
            WorldState.Set(CraftingSO.SealTrophy(ElementType.Moc));
            Assert.IsTrue(Loadout.UpgradeSeal(ElementType.Moc));
            Assert.AreEqual(3, Loadout.SealTier(ElementType.Moc));
            Assert.IsFalse(Loadout.SealCost(ElementType.Moc).Exists, "bậc cuối");

            WeaponSO sword = Craft.Weapon("kiem");
            WorldState.Set(WorldState.Inlay); // chưa mở khảm thì kiếm bị giữ ở Tàn Hỏa
            WorldState.Data.Weapon("kiem").element = (int)ElementType.Moc;
            Loadout.Equip(sword);
            Loadout.Apply();
            yield return null;
            Dummy(2f);
            Son.Vitals.TakeDamage(60f);
            Son.Vitals.GainSpirit(999f);
            float hp = Son.Vitals.Hp;
            if (Combat.Held.weapon != sword) Combat.Swap();
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Combat.CastWeapon(false));
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(hp + Son.Vitals.MaxHp * Craft.Seal(ElementType.Moc).value, Son.Vitals.Hp, 0.5f, "hồi đúng một lần mỗi chiêu");
        }

        [UnityTest]
        public IEnumerator UpgradingASwordSpendsMaterialsOnceAndSurvivesSaving()
        {
            WeaponSO sword = Craft.Weapon("kiem");
            Assert.IsFalse(Loadout.UpgradeWeapon(sword), "túi trống thì không nâng được");
            Recipe cost = Loadout.WeaponCost(sword);
            Give(cost);
            float before = Combat.WeaponPower;
            Assert.IsTrue(Loadout.UpgradeWeapon(sword));
            Assert.AreEqual(2, Loadout.WeaponTier("kiem"));
            Assert.Greater(Combat.WeaponPower, before);
            foreach (ItemCost c in cost.costs) Assert.AreEqual(0, Loadout.Have(c.item), c.item.id);
            if (cost.keep != null) Assert.IsTrue(Loadout.Owns(cost.keep), "vật giữ lại không được mất");
            Assert.IsFalse(Loadout.UpgradeWeapon(sword), "không đủ cho bậc sau");
            GameFlow.SaveHere();
            Assert.IsTrue(WorldState.Load());
            Assert.AreEqual(2, Loadout.WeaponTier("kiem"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ForgeEquipAndInlayFollowTheRules()
        {
            WeaponSO spear = Craft.Weapon("giao");
            Assert.IsFalse(Loadout.Equip(spear), "chưa rèn thì không mang được");
            Give(Loadout.WeaponCost(spear));
            Assert.IsTrue(Loadout.UpgradeWeapon(spear));
            Assert.IsTrue(Loadout.Equip(spear));
            Assert.AreEqual(spear, Combat.Slot(0).weapon);
            Assert.AreEqual("cung", Combat.Slot(1).weapon.id, "vũ khí xa giữ nguyên");

            Assert.IsFalse(Loadout.NextInlay(spear), "chưa hạ boss đầu tiên thì chưa khảm được");
            WorldState.Set(WorldState.Inlay);
            Assert.IsFalse(Loadout.NextInlay(spear), "chỉ có Hỏa thì không có gì để đổi");
            SON.Traversal.PlayerAbilities.Current.Grant(SON.Traversal.Ability.None, ElementType.Kim);
            Assert.IsTrue(Loadout.NextInlay(spear));
            Assert.AreEqual(ElementType.Kim, Combat.Slot(0).element);
            Assert.IsTrue(Loadout.NextInlay(spear));
            Assert.AreEqual(ElementType.Hoa, Combat.Slot(0).element, "chỉ đi qua nguyên tố đã chinh phục");
            yield return null;
        }

        [UnityTest]
        public IEnumerator SixArmourPiecesChangeTheirOwnStat()
        {
            PlayerVitals v = Son.Vitals;
            float hp = v.MaxHp, spirit = v.MaxSpirit;
            for (int i = 0; i < 6; i++) { Give(Loadout.GearCost((GearSlot)i)); Assert.IsTrue(Loadout.UpgradeGear((GearSlot)i), ((GearSlot)i).ToString()); }
            Assert.Greater(v.MaxHp, hp);
            Assert.Greater(v.MaxSpirit, spirit);
            Assert.Less(Son.DamageTaken, 1f);
            Assert.Less(Son.KnockbackTaken, 1f);
            Assert.Greater(Combat.GearDamage, 1f);
            Assert.Less(Son.Motor.DashCooldownScale, 1f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PotionsWorkOnceAndWearOff()
        {
            ToolBelt belt = ToolBelt.Current;
            int heal = Tool(ToolKind.Heal), rage = Tool(ToolKind.Rage);
            Assert.IsFalse(belt.Use(heal), "hết thuốc");
            Give(Craft.tools[heal].recipe);
            Assert.IsTrue(Loadout.Brew(heal));
            Assert.IsFalse(belt.Use(heal), "đầy máu thì không phí thuốc");
            Assert.AreEqual(1, WorldState.Data.tools[heal]);
            Son.Vitals.TakeDamage(60f);
            float hp = Son.Vitals.Hp;
            Assert.IsTrue(belt.Use(heal));
            Assert.Greater(Son.Vitals.Hp, hp);
            Assert.AreEqual(0, WorldState.Data.tools[heal]);

            WorldState.Data.tools[rage] = 1;
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(belt.Use(rage));
            Assert.Greater(Combat.BuffDamage, 1f);
            Assert.Greater(belt.Buff(ToolKind.Rage), 0.5f);
            Time.timeScale = 1f;
            belt.Clear();
            Assert.AreEqual(1f, Combat.BuffDamage);
        }

        [UnityTest]
        public IEnumerator SpikesHurtResinHoldsSporesPoison()
        {
            yield return new WaitForSeconds(0.5f);
            ToolBelt belt = ToolBelt.Current;
            foreach (ToolKind k in new[] { ToolKind.Spikes, ToolKind.Resin, ToolKind.Spores })
            {
                WorldState.Data.tools[Tool(k)] = 1;
                CombatTarget t = Dummy(k == ToolKind.Spores ? Combat.Facing * 6f : Combat.Facing * 1.4f);
                float hp = t.Armor.Hp;
                Assert.IsTrue(belt.Use(Tool(k)), k.ToString());
                yield return new WaitForSeconds(k == ToolKind.Spores ? 2f : 0.5f);
                if (k == ToolKind.Resin) Assert.IsTrue(t.RootRemaining > 0f, "nhựa phải trói chân");
                else Assert.Less(t.Armor.Hp, hp, k + " phải gây sát thương");
                UnityEngine.Object.Destroy(_dummy);
                Trap.ClearAll();
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator RuinedShrineNeedsStoneThenOpensTravelAndCrafting()
        {
            ShrineView s = UnityEngine.Object.FindAnyObjectByType<ShrineView>();
            Assert.IsFalse(s.Available, "chưa chạm vào thì chưa hỏi");
            Son.GetComponent<OriMovementController>().Teleport(s.transform.position);
            yield return Wait(() => s.Available, "đền bén lửa", 5f);
            Assert.IsFalse(s.Rebuild(), "không có đá thì không dựng được");
            int count = GameFlow.ShrineCount;
            Give(s.Cost);
            Assert.IsTrue(s.Rebuild());
            Assert.AreEqual(count + 1, GameFlow.ShrineCount);
            Assert.IsTrue(WorldState.Has(s.RebuiltFlag));
            yield return Wait(() => s.Available, "các khối đá về chỗ", 6f);
        }

        /// <summary>Quái đứng chồng lên người SON vẫn phải trúng tên (trước đây tên sinh ra ở sau lưng nó).</summary>
        [UnityTest]
        public IEnumerator ShotsHitEnemiesStandingRightOnTopOfSon()
        {
            if (Combat.HeldIndex == 0) Combat.Swap();
            yield return new WaitForSeconds(0.6f);
            CombatTarget t = Dummy(Combat.Facing * 0.1f);
            float hp = t.Armor.Hp;
            Combat.Attack();
            yield return new WaitForSeconds(0.8f);
            Assert.Less(t.Armor.Hp, hp);
        }

        /// <summary>Kim chỉ được trao khi nện đúng nhịp đủ số nhát; bỏ giữa chừng thì không mất gì và làm lại được.</summary>
        [UnityTest]
        public IEnumerator KimIsConqueredByForgingNotByTouching()
        {
            var g = new GameObject("Altar");
            g.transform.position = Son.transform.position;
            try
            {
                var view = new GameObject("View");
                view.transform.SetParent(g.transform, false);
                g.SetActive(false);
                var altar = g.AddComponent<AbilityAltar>();
                altar.Configure(SON.Traversal.Ability.None, ElementType.Kim, "ab_test", "", "ability.Kim", view, "ui_petal_kim");
                var trial = g.AddComponent<KimForgeTrial>();
                g.SetActive(true);
                altar.Interact();
                Assert.IsFalse(Loadout.Conquered(ElementType.Kim), "chạm vào thôi thì chưa được Kim");
                Assert.IsTrue(PlayerControl.Blocked);
                float end = Time.realtimeSinceStartup + 20f;
                while (ElementTrial.Current != null && Time.realtimeSinceStartup < end)
                {
                    if (trial.Perfect) trial.Blow();
                    yield return null;
                }
                Assert.IsNull(ElementTrial.Current, "nện đúng nhịp mà chưa xong");
                Assert.IsTrue(Loadout.Conquered(ElementType.Kim));
                Assert.IsTrue(WorldState.Has("ab_test"));
            }
            finally { UnityEngine.Object.Destroy(g); }
        }

        [UnityTest]
        public IEnumerator CraftScreenOpensLocksControlAndCloses()
        {
            foreach (ChapterUI.CraftMode m in Enum.GetValues(typeof(ChapterUI.CraftMode)))
                for (int tab = 0; tab < 4; tab++)
                {
                    bool closed = false;
                    ChapterUI.OpenCraft(m, () => closed = true, tab);
                    yield return null;
                    yield return null;
                    Assert.IsTrue(ChapterUI.CraftOpen && PlayerControl.Blocked, m + " trang " + tab);
                    ChapterUI.CloseCraftScreen();
                    yield return null;
                    Assert.IsTrue(closed && !ChapterUI.CraftOpen && !PlayerControl.Blocked, m + " trang " + tab);
                }
        }
    }
}
