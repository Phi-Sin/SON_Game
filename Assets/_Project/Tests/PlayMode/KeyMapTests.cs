using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SON.Chapter;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace SON.Tests
{
    /// <summary>P4-12: đổi phím, lưu lại, trùng thì đổi chỗ, tên phím theo thiết bị.</summary>
    public class KeyMapTests
    {
        const string Saved = "son.keys";
        string _kept;

        [SetUp]
        public void SetUp() { _kept = PlayerPrefs.GetString(Saved, ""); KeyMap.ResetAll(); }

        [TearDown]
        public void TearDown()
        {
            KeyMap.ResetAll();
            KeyMap.Use(false);
            if (_kept.Length > 0) { PlayerPrefs.SetString(Saved, _kept); ChapterContentSO.Current.input.LoadBindingOverridesFromJson(_kept); }
        }

        [Test]
        public void EveryActHasADistinctKey()
        {
            foreach (bool pad in new[] { false, true })
            {
                var acts = Enumerable.Range(0, KeyMap.Count).Select(i => (GameAct)i).Where(a => KeyMap.CanRebind(a, pad)).ToList();
                Assert.AreEqual(pad ? 12 : KeyMap.Count, acts.Count);
                if (!pad) Assert.AreEqual(acts.Count, acts.Select(a => KeyMap.PathOf(a, false)).Distinct().Count(), "hai việc chung phím mặc định");
            }
        }

        [Test]
        public void NewKeySwapsWithWhoeverHeldItAndIsSaved()
        {
            KeyMap.Set(GameAct.Flask, false, "/Keyboard/k");
            Assert.AreEqual("<Keyboard>/k", KeyMap.PathOf(GameAct.Flask, false));
            Assert.AreEqual("<Keyboard>/r", KeyMap.PathOf(GameAct.Skill, false), "kỹ năng 1 nhận lại phím cũ của bình hoa");
            StringAssert.Contains("Keyboard>/k", PlayerPrefs.GetString(Saved));
            StringAssert.Contains("[K]", KeyMap.Resolve("Bấm {R} để uống"), "lời nhắc đi theo phím mới");
            // đổi một nhánh của WASD không đụng các nhánh khác
            KeyMap.Set(GameAct.Left, false, "/Keyboard/z");
            Assert.AreEqual("<Keyboard>/z", KeyMap.PathOf(GameAct.Left, false));
            Assert.AreEqual("<Keyboard>/d", KeyMap.PathOf(GameAct.Right, false));
            KeyMap.ResetAll();
            Assert.AreEqual("<Keyboard>/r", KeyMap.PathOf(GameAct.Flask, false));
            Assert.IsFalse(PlayerPrefs.HasKey(Saved));
        }

        [UnityTest]
        public IEnumerator PadAndKeyboardShowTheirOwnNames()
        {
            var pad = InputSystem.AddDevice<Gamepad>("KeyMapTestPad");
            var board = InputSystem.AddDevice<Keyboard>("KeyMapTestBoard");
            try
            {
                pad.MakeCurrent();
                InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.South));
                yield return null;
                KeyMap.Use(true);
                Assert.AreEqual("A", KeyMap.Name(GameAct.Jump));
                StringAssert.Contains("[LB]", KeyMap.Resolve("{Q}"));
                KeyMap.Use(false);
                Assert.AreEqual("Space", KeyMap.Name(GameAct.Jump));
                // phím mới thật sự điều khiển được
                KeyMap.Set(GameAct.Map, false, "/Keyboard/p");
                InputSystem.QueueStateEvent(board, new KeyboardState(Key.P));
                bool hit = false;
                for (int i = 0; i < 5 && !hit; i++) { yield return null; hit = KeyMap.Pressed(GameAct.Map); }
                Assert.IsTrue(hit, "bấm phím mới mà không có gì xảy ra");
            }
            finally { InputSystem.RemoveDevice(pad); InputSystem.RemoveDevice(board); }
        }

        /// <summary>Không câu nào trong truyện nhắc một phím lạ.</summary>
        [Test]
        public void EveryKeyNamedInTheStoryIsKnown()
        {
            string all = ChapterContentSO.Current.story.text;
            foreach (Match m in Regex.Matches(all, @"\{([^{}""\[\]:,]{1,8})\}"))
            {
                string shown = KeyMap.Resolve(m.Value);
                Assert.IsTrue(new[] { "A", "D", "W", "S", "E", "L", "M", "Q", "R", "T", "F", "J", "K", "U", "SPACE", "SHIFT", "CTRL", "1", "2", "3", "4", "ESC", "TAB" }.Contains(m.Groups[1].Value), m.Value + " hiện thành " + shown);
            }
        }
    }
}
