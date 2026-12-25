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
using SON.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SON.Tests
{
    /// <summary>P4-07 trong game thật: chữ hiện dần, NPC giao và nhận nhiệm vụ, phân cảnh, nút bấm nhanh, câu đố, Lép.</summary>
    public class StoryFlowTests
    {
        string _save;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _save = Path.Combine(Application.temporaryCachePath, "son_test_story.json");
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

        static void Put(Vector2 at) => PlayerHealth.Current.GetComponent<OriMovementController>().Teleport(at + Vector2.up * 0.1f);

        static IEnumerator Finish()
        {
            float end = Time.realtimeSinceStartup + 20f;
            while (ChapterUI.Talking) { ChapterUI.Advance(); yield return null; if (Time.realtimeSinceStartup > end) Assert.Fail("Hội thoại không kết thúc"); }
        }

        [UnityTest]
        public IEnumerator TextAppearsOneCharacterAtATime()
        {
            yield return Go("DatHoang");
            bool done = false;
            ChapterUI.Talk(Story.Dialog("oru_2"), () => done = true);
            Assert.IsTrue(PlayerControl.Blocked, "đang nói thì khóa điều khiển");
            yield return new WaitForSecondsRealtime(0.3f);
            int a = ChapterUI.ShownCharacters;
            yield return new WaitForSecondsRealtime(0.4f);
            int b = ChapterUI.ShownCharacters;
            Assert.Greater(a, 0);
            Assert.Greater(b, a);
            Assert.IsFalse(ChapterUI.LineShown);
            yield return Wait(() => ChapterUI.LineShown, "gõ hết câu", 8f);
            yield return Finish();
            Assert.IsTrue(done);
            Assert.IsFalse(PlayerControl.Blocked);
        }

        /// <summary>Lép đang nói dở mà mở hội thoại: chữ trong hộp thoại vẫn phải chạy.</summary>
        [UnityTest]
        public IEnumerator DialogueKeepsTypingWhileLepIsStillTalking()
        {
            yield return Go("DatHoang");
            ChapterUI.Whisper("Tớ đang kể một câu chuyện rất dài về một đốm than không chịu tắt.");
            yield return new WaitForSecondsRealtime(0.2f);
            ChapterUI.Talk(Story.Dialog("oru_2"), null);
            yield return new WaitForSecondsRealtime(0.7f);
            Assert.Greater(ChapterUI.ShownCharacters, 5);
            Assert.IsFalse(ChapterUI.Whispering, "mở hội thoại thì Lép nhường lời");
            yield return Finish();
        }

        [UnityTest]
        public IEnumerator OneQuestCharacterTakesItemAndGivesReward()
        {
            yield return Go("LongThan");
            NpcTalker vui = NpcTalker.Find("vui");
            ResourceSO grass = ChapterContentSO.Current.Resource("co_tro");
            int had = WorldState.Data.tools[0];
            vui.Interact();
            yield return Finish();
            Assert.IsTrue(WorldState.Has("vui_ask"));
            vui.Interact();
            yield return Finish();
            Assert.IsFalse(WorldState.Has("vui_done"), "chưa có cỏ thì chưa xong");
            PlayerInventory.Current.Add(grass, 1);
            Assert.AreEqual(2, vui.News, "có đủ đồ thì hiện dấu ?");
            vui.Interact();
            yield return Finish();
            Assert.IsTrue(WorldState.Has("vui_done"));
            Assert.AreEqual(0, PlayerInventory.Current.Count(grass));
            Assert.AreEqual(had + 1, WorldState.Data.tools[0], "được một lọ cao");
        }

        [UnityTest]
        public IEnumerator MeetingLepPlaysACutsceneThenHeFollowsAndGivesHints()
        {
            yield return Go("LongThan");
            GameFlow.SkipCutscenes = false;
            StoryTrigger lep = UnityEngine.Object.FindObjectsByType<StoryTrigger>(FindObjectsInactive.Exclude).First(t => t.Scene == "lep");
            Put(lep.transform.position);
            yield return Wait(() => StoryDirector.Playing, "phân cảnh bắt đầu");
            Assert.IsTrue(PlayerControl.Blocked);
            yield return Wait(() => CameraDirector.Current.Focusing, "máy quay do phân cảnh dẫn", 2f);
            yield return Wait(() => ChapterUI.Talking, "Lép nói");
            yield return Finish();
            yield return Wait(() => !StoryDirector.Playing, "phân cảnh kết thúc");
            Assert.IsFalse(PlayerControl.Blocked);
            Assert.IsTrue(WorldState.Has(LepCompanion.Met));
            yield return null; yield return null;
            Assert.IsTrue(LepCompanion.Current.Visible);
            LepCompanion.Current.Answer();
            Assert.AreEqual("MQ-01", LepCompanion.Current.LastTip);
            Assert.IsTrue(ChapterUI.Whispering);
            Assert.IsFalse(PlayerControl.Blocked, "Lép nói thì vẫn chơi được");
            yield return Wait(() => !CameraDirector.Current.Focusing, "máy quay về SON");
        }

        [UnityTest]
        public IEnumerator MissedQteHurtsButNeverKills()
        {
            yield return Go("LongThan");
            GameFlow.SkipCutscenes = false;
            PlayerHealth p = PlayerHealth.Current;
            p.Vitals.TakeDamage(p.Vitals.Hp - 3f);
            StoryDirector.Play("danger_tantich", p.transform, null);
            int shown = 0;
            Qte last = null;
            float end = Time.realtimeSinceStartup + 40f;
            while (StoryDirector.Playing)
            {
                if (ChapterUI.Talking) ChapterUI.Advance();
                if (Qte.Current != null && last == null) { shown++; if (shown > 3) Qte.Current.Press(); }
                last = Qte.Current;
                Assert.Less(Time.realtimeSinceStartup, end, "phân cảnh bị kẹt");
                yield return null;
            }
            Assert.GreaterOrEqual(shown, 4, "hụt thì được bấm lại");
            Assert.IsFalse(p.IsDead);
            Assert.Greater(p.Vitals.Hp, 0f);
            Assert.AreEqual(1f, TimeScaleService.SlowMotion, "trả lại tốc độ game");
        }

        [UnityTest]
        public IEnumerator BellsMustRingInOrder()
        {
            yield return Go("XuongGiaKim");
            WorldState.Set("tictac_ask");
            PuzzleChime Bell(int i) => PuzzleChime.All.First(c => c.Done == "bells" && c.Order == i);
            var hit = new Rect(0f, 0f, 1f, 1f);
            Bell(0).Struck(ElementType.Hoa, hit);
            Bell(2).Struck(ElementType.Hoa, hit);
            Assert.IsFalse(Bell(0).Lit, "sai thứ tự thì tắt hết");
            yield return new WaitForSeconds(0.6f);
            for (int i = 0; i < 3; i++) Bell(i).Struck(ElementType.Hoa, hit);
            Assert.IsTrue(WorldState.Has("bells"));
        }
    }
}
