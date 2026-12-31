using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SON.Chapter;
using SON.Core;
using SON.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SON.Tests
{
    /// <summary>P4-13 trong game thật: nhạc đổi lớp theo trận đánh, lồng tiếng chạy cùng hộp thoại, lặn xuống nước thì nghe đục.</summary>
    public class AudioFlowTests
    {
        string _save;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _save = Path.Combine(Application.temporaryCachePath, "son_test_audio.json");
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

        [UnityTest]
        public IEnumerator MusicFollowsTheFightAndTalkingBeeps()
        {
            Assert.AreEqual("music_title", AudioDirector.MusicKey);
            GameFlow.StartAt(GameFlow.TestStarts.First(t => t.Area == "NgoaiO"));
            yield return null;
            yield return Wait(() => GameFlow.State == GameFlow.Mode.Playing && Area.Current != null && Area.Current.areaName == "NgoaiO", "Ngoại Ô");
            Assert.AreEqual(Area.Current.music, AudioDirector.MusicKey);
            float end = Time.realtimeSinceStartup + 1.2f;
            while (Time.realtimeSinceStartup < end) { AudioDirector.Threat(); yield return null; }
            Assert.Greater(AudioDirector.CombatMix, 0.9f, "lớp đánh nhau phải lên");
            yield return Wait(() => AudioDirector.CombatMix < 0.01f, "hết quái thì lớp đánh nhau phải lắng xuống", 12f);

            bool done = false;
            ChapterUI.Talk(Story.Dialog("oru_1"), () => done = true);
            end = Time.realtimeSinceStartup + 2f;
            while (!AudioDirector.Beeping && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(AudioDirector.Beeping, "chữ hiện ra phải có tiếng tít");
            end = Time.realtimeSinceStartup + 20f;
            while (ChapterUI.Talking && Time.realtimeSinceStartup < end) { ChapterUI.Advance(); yield return null; }
            Assert.IsTrue(done);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsFalse(AudioDirector.Beeping, "đóng hộp thoại thì tiếng phải dừng");
        }
    }
}
