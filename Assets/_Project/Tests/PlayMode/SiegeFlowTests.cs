using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SON.Chapter;
using SON.Combat;
using SON.Core;
using SON.Enemies;
using SON.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SON.Tests
{
    /// <summary>P4-11, P4-08, P8-05 trong game thật: giữ thung lũng, bản đồ và sương mù, quái hai màu, kết thúc thật.</summary>
    public class SiegeFlowTests
    {
        string _save;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _save = Path.Combine(Application.temporaryCachePath, "son_test_siege.json");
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

        static IEnumerator Go(GameFlow.TestStart start)
        {
            GameFlow.StartAt(start);
            yield return null;
            yield return Wait(() => GameFlow.State == GameFlow.Mode.Playing && Area.Current != null && Area.Current.areaName == start.Area, start.Area);
        }

        static GameFlow.TestStart Start(string label) => GameFlow.TestStarts.First(t => t.Label.Contains(label));
        static GameFlow.TestStart Late(string area, string entry, string flags)
        {
            GameFlow.TestStart t = Start("Boss Hỗn Mang Lõi");
            return new GameFlow.TestStart("test", area, entry, t.Abilities, t.Elements, t.Flags + flags, 10, 40);
        }
        static SiegeCore Bell(string id) => UnityEngine.Object.FindObjectsByType<SiegeCore>(FindObjectsInactive.Exclude).First(s => s.DoneFlag == id);

        static IEnumerator HoldTheValley(string start, string id)
        {
            yield return Go(Start(start));
            SiegeCore bell = Bell(id);
            yield return Wait(() => bell.Available, "tiếng gọi thung lũng mở chuông");
            bell.Interact();
            Assert.IsTrue(SiegeCore.Running);
            PlayerHealth son = PlayerHealth.Current;
            int waves = 0, last = -1;
            float end = Time.realtimeSinceStartup + 60f;
            while (!WorldState.Has(id))
            {
                Assert.Less(Time.realtimeSinceStartup, end, "trận giữ thung lũng không kết thúc");
                son.Vitals.RestoreAll();
                if (bell.Zone.Turn > last) { last = bell.Zone.Turn; waves++; }
                for (int i = 0; i < bell.Zone.Count; i++) bell.Zone.Living(i)?.TakeTrueDamage(99999f, FeedKind.Damage);
                yield return null;
            }
            Assert.AreEqual(3, waves, "đúng ba đợt");
            yield return Wait(() => !SiegeCore.Running && WorldState.Has("scene_" + id.Replace("_", "") + "_end"), "cảnh sau trận");
            Assert.IsFalse(bell.Available, "giữ xong rồi thì chuông thôi gọi");
        }

        [UnityTest]
        public IEnumerator FirstSiegeHasThreeWavesAndEnds() => HoldTheValley("lần một", "siege_1");

        [UnityTest]
        public IEnumerator SecondSiegeHasThreeWavesAndEnds() => HoldTheValley("lần hai", "siege_2");

        [UnityTest]
        public IEnumerator LosingTheHeartLetsSonTryAgain()
        {
            yield return Go(Start("lần một"));
            SiegeCore bell = Bell("siege_1");
            yield return Wait(() => bell.Available, "chuông");
            bell.Interact();
            yield return Wait(() => bell.Zone.Count > 0, "đợt đầu");
            // giữ quái sống và đứng yên: đài phải cạn dần
            float before = bell.Health, t = Time.time;
            while (Time.time < t + 2f) { PlayerHealth.Current.Vitals.RestoreAll(); yield return null; }
            Assert.Less(bell.Health, before);
            typeof(SiegeCore).GetField("_hp", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(bell, 0.01f);
            yield return Wait(() => bell == null && GameFlow.State == GameFlow.Mode.Playing, "về đền gần nhất");
            Assert.IsFalse(SiegeCore.Running);
            Assert.IsFalse(WorldState.Has("siege_1"));
            yield return Wait(() => Bell("siege_1").Available, "đánh chuông lại được");
        }

        /// <summary>Căn cứ: thiếu nguyên liệu thì không dựng được, đủ thì công trình mọc lên, trừ đúng giá và công dụng vào người ngay.</summary>
        [UnityTest]
        public IEnumerator ValleySitesAreBuiltAndHelpForever()
        {
            yield return Go(Late("DatHoang", "hub", "thuy_restored|hoa_restored"));
            var sites = UnityEngine.Object.FindObjectsByType<BaseSite>(FindObjectsInactive.Exclude).ToDictionary(s => s.Element);
            Assert.AreEqual(5, sites.Count);
            var craft = SON.Progression.CraftingSO.Current;
            var bag = SON.Progression.PlayerInventory.Current;
            var combat = PlayerHealth.Current.GetComponent<PlayerCombat>();
            foreach (var s in craft.sites) foreach (var c in s.recipe.costs) bag.Spend(c.item, Loadout.Have(c.item));
            float power = combat.GearDamage, spirit = PlayerHealth.Current.Vitals.MaxSpirit;
            foreach (BaseSite s in sites.Values) Assert.IsFalse(s.Build(), s.Element + ": chưa có nguyên liệu");
            foreach (var s in craft.sites) foreach (var c in s.recipe.costs) bag.Add(c.item, c.count);
            foreach (BaseSite s in sites.Values) Assert.IsTrue(s.Build(), s.Element.ToString());
            foreach (var s in craft.sites) foreach (var c in s.recipe.costs) Assert.AreEqual(0, Loadout.Have(c.item), c.item.displayName);
            Assert.AreEqual(power * 1.1f, combat.GearDamage, 0.001f);
            Assert.AreEqual(spirit + 40f, PlayerHealth.Current.Vitals.MaxSpirit, 0.01f);
            Assert.Less(combat.CooldownScale, 1f);
            Assert.IsFalse(sites[ElementType.Kim].Build(), "không dựng hai lần");
            yield return new WaitForSeconds(3f);
            Assert.IsTrue(sites.Values.All(s => s.Built));
            Assert.AreEqual(6, UnityEngine.Object.FindFirstObjectByType<HeartBloom>().Level);
        }

        [UnityTest]
        public IEnumerator SiegeScenesPlayToTheEnd()
        {
            yield return Go(Start("lần một"));
            GameFlow.SkipCutscenes = false;
            foreach (string id in new[] { "siege1_call", "siege1_end", "siege2_call", "siege2_end" })
            {
                bool done = false;
                StoryDirector.Play(id, PlayerHealth.Current.transform, () => done = true);
                float end = Time.realtimeSinceStartup + 60f;
                while (!done) { if (ChapterUI.Talking) ChapterUI.Advance(); Assert.Less(Time.realtimeSinceStartup, end, id); yield return null; }
            }
            Assert.IsFalse(PlayerControl.Blocked);
        }

        [UnityTest]
        public IEnumerator MapShowsOnlyWhatWasWalked()
        {
            yield return Go(Start("Ngoại Ô"));
            MapArea a = ChapterContentSO.Current.map.Find("NgoaiO");
            yield return null;
            float first = MapFog.Share(a, MapFog.Of("NgoaiO"));
            Assert.Greater(first, 0f);
            Assert.Less(first, 0.3f, "mới vào thì chưa thấy cả khu");
            MapFog.Walk(new Vector2(a.w, a.h * 0.5f));
            Assert.Greater(MapFog.Share(a, MapFog.Of("NgoaiO")), first);
            ChapterUI.OpenMap();
            Assert.IsTrue(ChapterUI.MapOpen);
            Assert.AreEqual("NgoaiO", ChapterUI.MapPicked);
            Assert.IsTrue(TimeScaleService.Paused);
            yield return null;
            ChapterUI.CloseMap();
            Assert.IsFalse(ChapterUI.MapOpen);
            Assert.IsFalse(TimeScaleService.Paused);
            Assert.IsFalse(PlayerControl.Blocked);
            // sương mù nằm trong bản lưu
            GameFlow.SaveHere();
            Assert.IsTrue(WorldState.Load());
            Assert.Greater(MapFog.Share(a, MapFog.Of("NgoaiO")), first);
        }

        [UnityTest]
        public IEnumerator TwoColourBossWaitsInTheOldRoomAndChangesElement()
        {
            yield return Go(Late("KhoVuKhi", "kho", "siege_1|elite_down"));
            EncounterZone room = UnityEngine.Object.FindObjectsByType<EncounterZone>(FindObjectsInactive.Exclude).First(z => z.Need.Contains("siege_1"));
            Assert.IsTrue(room.enabled);
            PlayerHealth.Current.GetComponent<OriMovementController>().Teleport(new Vector2(room.Bounds.center.x, room.Bounds.yMin + 1.2f));
            yield return Wait(() => room.Count > 0 && room.Living(0) != null, "quái hai màu hiện ra");
            CombatTarget t = room.Living(0);
            Assert.AreEqual(ElementType.Kim, t.Element);
            float end = Time.realtimeSinceStartup + 40f;
            while (t.Element == ElementType.Kim) { Assert.Less(Time.realtimeSinceStartup, end, "không đổi hệ"); PlayerHealth.Current.Vitals.RestoreAll(); yield return null; }
            Assert.AreEqual(ElementType.Thuy, t.Element);
            t.TakeTrueDamage(99999f, FeedKind.Damage);
            yield return Wait(() => WorldState.Has("mutant_kim"), "ghi lại đã hạ");
        }

        [UnityTest]
        public IEnumerator TwoColourBossStaysAwayBeforeTheFirstSiege()
        {
            yield return Go(Start("Kho Vũ Khí"));
            EncounterZone room = UnityEngine.Object.FindObjectsByType<EncounterZone>(FindObjectsInactive.Exclude).First(z => z.Need != null && z.Need.Contains("siege_1"));
            Assert.IsFalse(room.enabled);
        }

        [UnityTest]
        public IEnumerator EveryMemoryReadOpensTheTrueEnding()
        {
            string all = string.Join("|", Enumerable.Range(1, Story.Memories).Select(i => "stele_" + i));
            yield return Go(Late("DatHoang", "hub", "loi_restored|lep_loiend|siege_1|siege_2|" + all));
            Assert.AreEqual(18, Story.Memories);
            Assert.IsTrue(WorldState.Has("memory_all"));
            Assert.IsTrue(Story.Ending("that").Length >= 5);
            NpcTalker lep = NpcTalker.Find("lep");
            Assert.IsNotNull(lep);
            lep.Interact();
            float end = Time.realtimeSinceStartup + 30f;
            while (!WorldState.Has("true_end")) { if (ChapterUI.Talking) ChapterUI.Advance(); Assert.Less(Time.realtimeSinceStartup, end); yield return null; }
            yield return Wait(() => GameFlow.State != GameFlow.Mode.Playing, "vào đoạn kết");
            yield return Wait(() => GameFlow.State == GameFlow.Mode.Playing && !PlayerControl.Blocked, "trở lại thung lũng");
        }
    }
}
