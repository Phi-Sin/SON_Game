using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SON.Chapter;
using SON.Combat;
using SON.Core;
using SON.Player;
using SON.Traversal;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SON.Tests
{
    /// <summary>P7-05: luồng chương 1 trong game thật: menu chờ, chơi mới, cổng nguyên tố, lưu và chơi tiếp, chết và hồi sinh.</summary>
    public class ChapterFlowTests
    {
        string _save;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _save = Path.Combine(Application.temporaryCachePath, "son_test_save.json");
            if (File.Exists(_save)) File.Delete(_save);
            WorldState.PathOverride = _save;
            yield return SceneManager.LoadSceneAsync("PersistentCore", LoadSceneMode.Single);
            GameFlow.SkipCutscenes = true;
            yield return Wait(() => GameFlow.State == GameFlow.Mode.Title && ChapterUI.MenuOpen, "menu chờ");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            WorldState.PathOverride = null;
            GameFlow.SkipCutscenes = false;
            if (File.Exists(_save)) File.Delete(_save);
            PlayerControl.Set(ControlLock.Transition, false);
            PlayerControl.Set(ControlLock.Cutscene, false);
            PlayerControl.Set(ControlLock.Menu, false);
            TimeScaleService.Reset();
            Scene empty = SceneManager.CreateScene("Empty_" + Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s != empty && (s.name == "PersistentCore" || s.name.StartsWith(GameFlow.ScenePrefix))) yield return SceneManager.UnloadSceneAsync(s);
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

        static IEnumerator Go(string area)
        {
            GameFlow.StartAt(GameFlow.TestStarts.First(t => t.Area == area));
            yield return null;
            yield return Wait(() => GameFlow.State == GameFlow.Mode.Playing && Area.Current != null && Area.Current.areaName == area, area);
        }

        static void Put(float x, float y) => PlayerHealth.Current.GetComponent<OriMovementController>().Teleport(new Vector2(x, y));

        [UnityTest]
        public IEnumerator NewGameStartsInEmberCave()
        {
            GameFlow.NewGame();
            yield return Wait(() => GameFlow.State == GameFlow.Mode.Playing, "vào game");
            Assert.AreEqual("LongThan", Area.Current.areaName);
            Assert.IsFalse(ChapterUI.MenuOpen);
        }

        [UnityTest]
        public IEnumerator ChainGateOpensOnlyWithKim()
        {
            yield return Go("KhoVuKhi");
            PlayerAbilities.Current.Grant(Ability.None, ElementType.Kim);
            GameFlow.ApplyWeapon();
            PlayerCombat c = PlayerHealth.Current.GetComponent<PlayerCombat>();
            Put(340f, 142.1f);
            yield return new WaitForSeconds(0.2f);
            Put(347f, 142.1f);
            yield return new WaitForSeconds(0.2f);
            if (c.Facing < 0) Assert.Inconclusive("SON phải quay mặt sang phải");
            Assert.AreEqual(ElementType.Hoa, c.Held.element, "kiếm mang Tàn Hỏa");
            c.Attack();
            yield return new WaitForSeconds(0.9f);
            Assert.IsFalse(WorldState.Has("gate_kho1"), "Hỏa không được mở cổng xích");
            c.Swap();
            Assert.AreEqual(ElementType.Kim, c.Held.element, "vũ khí xa tự nhận Kim");
            for (int i = 0; i < 4 && !WorldState.Has("gate_kho1"); i++) { c.Attack(); yield return new WaitForSeconds(0.4f); }
            Assert.IsTrue(WorldState.Has("gate_kho1"), "Kim phải mở được cổng xích");
        }

        [UnityTest]
        public IEnumerator ContinueRestoresAreaAbilitiesAndFlags()
        {
            yield return Go("KhoVuKhi");
            WorldState.Set("hammer");
            GameFlow.SaveHere();
            Assert.IsTrue(File.Exists(_save));
            GameFlow.ToTitle();
            yield return null;
            yield return Wait(() => GameFlow.State == GameFlow.Mode.Title && ChapterUI.MenuOpen, "về menu");
            GameFlow.Continue();
            yield return null;
            yield return Wait(() => GameFlow.State == GameFlow.Mode.Playing, "chơi tiếp");
            Assert.AreEqual("KhoVuKhi", Area.Current.areaName);
            Assert.IsTrue(WorldState.Has("hammer"));
            Assert.IsTrue(PlayerAbilities.Current.Set.Has(Ability.WallCling));
        }

        [UnityTest]
        public IEnumerator DeathReturnsToCheckpointWithFullHealth()
        {
            yield return Go("NgoaiO");
            Vector2 start = PlayerHealth.Current.transform.position;
            PlayerHealth.Current.Kill();
            yield return Wait(() => GameFlow.State == GameFlow.Mode.Busy, "ngã xuống");
            yield return Wait(() => GameFlow.State == GameFlow.Mode.Playing && !PlayerHealth.Current.IsDead, "hồi sinh");
            Assert.Less(Vector2.Distance(start, PlayerHealth.Current.transform.position), 3f);
            Assert.AreEqual(PlayerHealth.Current.Vitals.MaxHp, PlayerHealth.Current.Vitals.Hp, 0.01f);
            Assert.AreEqual(1, WorldState.Data.deaths);
        }
    }
}
