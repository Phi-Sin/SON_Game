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

        /// <summary>Mọi phân cảnh của bốn vùng sau chạy được từ đầu tới cuối, bấm trúng hết QTE, xong thì trả điều khiển.</summary>
        [UnityTest]
        public IEnumerator EverySceneOfTheRegionPlaysToTheEnd([Values("tho", "thuy", "hoa", "loi")] string realm)
        {
            string[] ids = realm == "tho" ? new[] { "wonder_tho", "wonder_samac", "wonder_moquang", "danger_tho", "meet_thach_home", "meet_chuot", "weights_done", "power_ab_slam", "power_ab_pillar", "power_ab_tho", "ret_wake", "ret_phase2", "ret_phase3", "ret_finish" }
                : realm == "thuy" ? new[] { "wonder_thuy", "wonder_thac", "wonder_daysau", "danger_thuy", "meet_luu", "sluices_done", "power_ab_dive", "power_ab_bash", "power_ab_thuy", "megalo_wake", "megalo_phase2", "megalo_phase3", "megalo_finish" }
                : realm == "hoa" ? new[] { "wonder_hoa", "wonder_suonlua", "danger_hoa", "meet_nhat", "braziers_done", "power_ab_glide", "power_ab_hoa", "phuong_wake", "phuong_phase2", "phuong_phase3", "phuong_finish" }
                : new[] { "wonder_loi", "before_core", "five_petals", "honmang_wake", "honmang_phase2", "honmang_phase3", "honmang_finish" };
            Realm r = Realms.All.First(q => q.Id == realm);
            yield return Go(r.Areas.Last());
            GameFlow.SkipCutscenes = false;
            PlayerHealth p = PlayerHealth.Current;
            Time.captureDeltaTime = 0.06f;
            foreach (string id in ids)
            {
                Assert.IsTrue(Story.File.scenes.Any(s => s.id == id), "thiếu phân cảnh " + id);
                p.Vitals.RestoreAll();
                StoryDirector.Play(id, p.transform, null);
                Assert.IsTrue(StoryDirector.Playing, id + " không chạy");
                float end = Time.realtimeSinceStartup + 40f;
                while (StoryDirector.Playing)
                {
                    if (ChapterUI.Talking) ChapterUI.Advance();
                    if (Qte.Current != null) Qte.Current.Press();
                    if (Time.realtimeSinceStartup > end) { Time.captureDeltaTime = 0f; Assert.Fail("phân cảnh bị kẹt: " + id); }
                    yield return null;
                }
                Assert.IsFalse(p.IsDead, id);
                Assert.AreEqual(1f, TimeScaleService.SlowMotion, id + " chưa trả lại tốc độ game");
            }
            Time.captureDeltaTime = 0f;
        }

        /// <summary>Ba câu đố của ba vùng: đánh đúng thứ tự (hoặc đủ nhanh) thì mở.</summary>
        [UnityTest]
        public IEnumerator RegionPuzzleOpens([Values("MoQuang", "ThacNuoc", "DongTro")] string area)
        {
            yield return Go(area);
            string done = area == "MoQuang" ? "weights" : area == "ThacNuoc" ? "sluices" : "braziers", ask = area == "MoQuang" ? "thach_weigh" : area == "ThacNuoc" ? "trai_ask" : "tro_ask";
            PuzzleChime[] all = PuzzleChime.All.Where(c => c.Done == done).OrderBy(c => c.Order).ToArray();
            Assert.AreEqual(3, all.Length);
            var hit = new Rect(0f, 0f, 1f, 1f);
            foreach (PuzzleChime c in all) c.Struck(ElementType.Hoa, hit);
            Assert.IsFalse(WorldState.Has(done), "chưa ai nhờ thì chưa mở");
            WorldState.Set(ask);
            yield return new WaitForSeconds(0.7f);
            foreach (PuzzleChime c in all) c.Struck(ElementType.Hoa, hit);
            Assert.IsTrue(WorldState.Has(done));
        }

        /// <summary>Lặn: hết hơi thì mất máu, chạm bong bóng thì thở lại.</summary>
        [UnityTest]
        public IEnumerator DivingNeedsAir()
        {
            yield return Go("DaySau");
            PlayerHealth p = PlayerHealth.Current;
            AirBubble b = AirBubble.All.OrderBy(q => q.transform.position.y).First();
            Vector2 at = b.transform.position;
            Put(at + new Vector2(0f, 9f));
            yield return new WaitForSeconds(0.4f);
            Assert.IsNotNull(BreathMeter.Current, "khu có nước sâu phải có đồng hồ dưỡng khí");
            BreathMeter.Current.Set(0f);
            float hp = p.Vitals.Hp;
            yield return new WaitForSeconds(0.5f);
            Assert.Less(p.Vitals.Hp, hp, "hết hơi thì mất máu");
            Put(at + Vector2.down);
            yield return new WaitForSeconds(0.4f);
            Assert.Greater(BreathMeter.Current.Air, 0.6f, "chạm bong bóng thì thở lại");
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
