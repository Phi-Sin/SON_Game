using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SON.Chapter;
using SON.EditorTools.Chapter;
using UnityEditor;
using UnityEngine;

namespace SON.Tests
{
    /// <summary>P4-07: dữ liệu cốt truyện khớp với bản đồ, hình và vật phẩm; mỗi khu gặp được hai đến ba NPC.</summary>
    public class StoryDataTests
    {
        static readonly HashSet<string> Acts = new HashSet<string> { "look", "back", "wait", "say", "walk", "face", "dash", "jump", "strike", "sound", "music", "fx", "shake", "title", "flag", "reveal", "swarm", "disperse", "boss", "qte" };
        static readonly HashSet<string> Keys = new HashSet<string> { "J", "SPACE", "SHIFT", "MASH" };
        StoryFile _f;
        HashSet<string> _dialogs, _scenes;

        [SetUp]
        public void SetUp()
        {
            _f = JsonUtility.FromJson<StoryFile>(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Story/chapter1.json").text);
            _dialogs = new HashSet<string>(_f.dialogs.Select(d => d.id));
            _scenes = new HashSet<string>(_f.scenes.Select(s => s.id));
        }

        [Test]
        public void EveryAreaHasTwoToThreeCharacters()
        {
            foreach (string area in ChapterSceneBuilder.Areas)
            {
                // vùng mới tính theo cả vùng (test dưới); khu của Kim và Mộc thì khu nào cũng phải có người
                if (area.StartsWith("Den") || System.Array.IndexOf(Realms.Kim.Areas, area) < 0 && System.Array.IndexOf(Realms.Moc.Areas, area) < 0) continue; // đền thử thách: chỉ có SON và thứ đuổi theo
                int n = ChapterReach.Load(area).ents.Where(e => e.t == "npc" && (area != "DatHoang" || e.id != "lep")).Select(e => e.id).Distinct().Count();
                Assert.That(n, Is.InRange(2, 3), area);
            }
        }

        [Test]
        public void EveryRegionHasAtLeastThreeCharacters()
        {
            foreach (Realm r in Realms.All) Assert.GreaterOrEqual(r.Areas.SelectMany(a => ChapterReach.Load(a).ents).Where(e => e.t == "npc").Select(e => e.id).Distinct().Count(), 3, r.Id);
        }

        [Test]
        public void EveryCharacterHasPortraitSpriteAndVoice()
        {
            foreach (StoryNpc n in _f.npcs)
            {
                Assert.IsNotNull(SpriteBankSO.Get("npc_" + n.id + "_idle"), "hình " + n.id);
                VfxFrames("face_" + n.id);
                Assert.Greater(n.voice, 0f, "giọng " + n.id);
            }
            VfxFrames("face_son");
            foreach (LevelEnt e in ChapterSceneBuilder.Areas.SelectMany(a => ChapterReach.Load(a).ents).Where(e => e.t == "npc")) Assert.IsTrue(_f.npcs.Any(n => n.id == e.id), e.id);
        }

        static void VfxFrames(string id)
        {
            var c = SpriteBankSO.Get(id);
            Assert.IsNotNull(c, id);
            Assert.AreEqual(3, c.frames.Length, id + ": ngậm miệng, mở miệng, nhắm mắt");
        }

        [Test]
        public void TalksQuizzesAndScenesPointToRealThings()
        {
            foreach (StoryNpc n in _f.npcs)
                foreach (StoryTalk t in n.talks)
                {
                    Assert.IsTrue(_dialogs.Contains(t.dialog), $"{n.id}: {t.dialog}");
                    Assert.IsTrue(Rewards.Valid(t.cost), $"{n.id}: giá {t.cost}");
                    Assert.IsTrue(Rewards.Valid(t.gift), $"{n.id}: quà {t.gift}");
                    if (!string.IsNullOrEmpty(t.quiz)) Assert.IsTrue(_f.quizzes.Any(q => q.id == t.quiz), t.quiz);
                    if (!string.IsNullOrEmpty(t.scene)) Assert.IsTrue(_scenes.Contains(t.scene), t.scene);
                }
            foreach (StoryQuiz q in _f.quizzes)
            {
                Assert.That(q.right, Is.InRange(0, q.options.Length - 1), q.id);
                Assert.IsTrue(_dialogs.Contains(q.ok) && _dialogs.Contains(q.bad) && Rewards.Valid(q.gift), q.id);
            }
            foreach (StoryScene s in _f.scenes)
                foreach (StoryBeat b in s.beats)
                {
                    Assert.IsTrue(Acts.Contains(b.act), $"{s.id}: {b.act}");
                    if (b.act == "say") Assert.IsTrue(_dialogs.Contains(b.key), $"{s.id}: {b.key}");
                    if (b.act == "qte") Assert.IsTrue(Keys.Contains(b.key), $"{s.id}: {b.key}");
                    if (b.act == "fx") Assert.IsNotNull(SpriteBankSO.Fx(b.key), $"{s.id}: {b.key}");
                }
            foreach (LevelEnt e in ChapterSceneBuilder.Areas.SelectMany(a => ChapterReach.Load(a).ents))
            {
                if (e.t == "event") Assert.IsTrue(_scenes.Contains(e.id), e.id);
                if (e.t == "chime") Assert.IsTrue(_scenes.Contains(e.text), e.id);
                if (e.t == "relic") { Assert.IsTrue(_f.texts.Any(t => t.id == e.text), e.id); Assert.IsNotNull(SpriteBankSO.Get("prop_" + e.kind), e.kind); }
            }
        }

        /// <summary>Bước nhiệm vụ nào cũng có thứ trong game bật cờ hoàn thành, và Lép có câu gợi ý cho bước đó.</summary>
        [Test]
        public void EveryQuestStepCanBeFinishedAndHasAHint()
        {
            var flags = new HashSet<string> { "hammer", "core_kim", "ab_kim", "ab_wall" };
            foreach (Realm r in Realms.All) { flags.Add(r.BossFlag); flags.Add(r.CoreFlag); flags.Add(r.RestoredFlag); }
            foreach (StoryNpc n in _f.npcs) foreach (StoryTalk t in n.talks) flags.Add(t.set);
            foreach (StoryQuiz q in _f.quizzes) flags.Add(q.set);
            foreach (string area in ChapterSceneBuilder.Areas)
            {
                flags.Add("visit_" + area);
                foreach (LevelEnt e in ChapterReach.Load(area).ents) { flags.Add(e.id); flags.Add(e.done); flags.Add($"zone_{area}_{e.id}"); if (e.t == "event") flags.Add("scene_" + e.id); if (e.t == "stele") flags.Add("stele_" + e.text.Substring(5)); }
            }
            // đủ mọi Mảnh Hồi Ức thì game tự bật cờ này
            if (Enumerable.Range(1, _f.texts.Count(t => System.Text.RegularExpressions.Regex.IsMatch(t.id, @"^stele[1-9]\d*$"))).All(i => flags.Contains("stele_" + i))) flags.Add("memory_all");
            foreach (StoryQuest q in _f.quests)
                foreach (StoryStep s in q.steps)
                {
                    foreach (string f in s.done.Split('|')) Assert.IsTrue(flags.Contains(f), $"{q.id}: không gì bật cờ '{f}'");
                    Assert.IsNotEmpty(s.hint, $"{q.id}: {s.text}");
                }
        }
    }
}
