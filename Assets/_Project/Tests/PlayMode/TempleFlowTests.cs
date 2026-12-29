using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SON.Chapter;
using SON.Combat;
using SON.Core;
using SON.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SON.Tests
{
    /// <summary>P8-05 trong game thật: bị thứ đuổi theo bắt thì về đầu chặng mà không mất máu, lấy hạt sương thì nó rút, cổng đá khóa và mở.</summary>
    public class TempleFlowTests
    {
        string _save;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _save = Path.Combine(Application.temporaryCachePath, "son_test_temple.json");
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
            PlayerControl.Reset();
            TimeScaleService.Reset();
            Scene empty = SceneManager.CreateScene("Empty_" + Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s != empty && (s.name == "PersistentCore" || Realms.IsAreaScene(s.name))) yield return SceneManager.UnloadSceneAsync(s);
            }
        }

        static IEnumerator Wait(Func<bool> until, string what, float seconds = 20f)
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

        [UnityTest]
        public IEnumerator CaughtMeansBackToTheStageWithoutLosingHealth()
        {
            yield return Go("DenKim");
            PlayerHealth son = PlayerHealth.Current;
            Vector2 start = son.transform.position;
            yield return null;
            ChaseTrial chase = ChaseTrial.Current;
            Assert.IsNotNull(chase);
            Assert.IsFalse(chase.Running, "đứng ở cửa thì chưa có gì đuổi");
            // bước qua vạch rồi đứng yên
            son.GetComponent<OriMovementController>().Teleport(start + new Vector2(23f, 1f));
            yield return Wait(() => chase.Running, "bão từ tới");
            float hp = son.Vitals.Hp;
            yield return Wait(() => chase.Retries == 1, "bão đuổi kịp người đứng yên", 40f);
            Assert.AreEqual(hp, son.Vitals.Hp, 0.01f, "đền không trừ máu");
            Assert.Less(Vector2.Distance(son.transform.position, start), 6f, "về đầu chặng");
            // lấy được hạt sương thì nó rút và không quay lại
            son.GetComponent<OriMovementController>().Teleport(start + new Vector2(23f, 1f));
            yield return Wait(() => chase.Running, "bão từ tới lần nữa");
            WorldState.Set("dew_kim");
            yield return Wait(() => !chase.Running, "bão rút");
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(chase.Running);
            Assert.AreEqual(1, chase.Retries);
        }

        [UnityTest]
        public IEnumerator StoneDoorTellsWhyItIsShutThenOpens()
        {
            yield return Go("DenKim");
            GameFlow.Travel("DaiTanTich", "door_den", "door");
            yield return Wait(() => GameFlow.State == GameFlow.Mode.Playing && Area.Current != null && Area.Current.areaName == "DaiTanTich", "ra khỏi đền");
            StoneDoor door = UnityEngine.Object.FindObjectsByType<StoneDoor>(FindObjectsInactive.Exclude).First(d => d.ToArea == "DenKim");
            Assert.IsTrue(door.Open);
            string[] need = door.Need.Split('|');
            var flags = (System.Collections.Generic.HashSet<string>)typeof(WorldState).GetField("s_flags", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
            flags.ExceptWith(need);
            Assert.IsFalse(door.Open);
            Assert.IsNotEmpty(door.Reason);
            door.Interact();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual("DaiTanTich", Area.Current.areaName, "cổng khóa thì không đi đâu cả");
            foreach (string f in need) WorldState.Set(f);
            Assert.IsTrue(door.Open);
            door.Interact();
            yield return Wait(() => GameFlow.State == GameFlow.Mode.Playing && Area.Current != null && Area.Current.areaName == "DenKim", "bước qua cổng");
        }
    }
}
