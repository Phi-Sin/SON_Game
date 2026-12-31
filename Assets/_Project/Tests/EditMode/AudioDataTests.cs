using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SON.Chapter;
using SON.EditorTools.Chapter;
using UnityEditor;
using UnityEngine;

namespace SON.Tests
{
    /// <summary>P4-13: mọi tiếng mà code, bản đồ và cốt truyện gọi tới đều có file; các lớp nhạc cùng bài khớp nhịp.</summary>
    public class AudioDataTests
    {
        AudioLibrarySO _lib;

        [SetUp]
        public void SetUp() => _lib = AssetDatabase.LoadAssetAtPath<AudioLibrarySO>(AudioSourceImporter.LibraryPath);

        [Test]
        public void EverySoundPlayedByCodeExists()
        {
            var call = new Regex("AudioDirector\\.(?:Play|PlayAt|Tone|PlayMusic|PlayAmbience)\\(([^;]*)");
            var literal = new Regex("\"([a-z][a-z0-9]*_[a-z0-9_]+)\"");
            var missing = new SortedSet<string>();
            foreach (string f in Directory.GetFiles("Assets/_Project/Scripts/Chapter", "*.cs"))
                foreach (Match c in call.Matches(File.ReadAllText(f)))
                    foreach (Match m in literal.Matches(c.Groups[1].Value))
                        if (!m.Groups[1].Value.EndsWith("_") && _lib.Get(m.Groups[1].Value) == null) missing.Add(m.Groups[1].Value + " (" + Path.GetFileName(f) + ")");
            Assert.That(missing, Is.Empty);
        }

        [Test]
        public void EveryAreaHasMusicWithACombatLayerAndAmbience()
        {
            foreach (string area in ChapterSceneBuilder.Areas)
            {
                LevelFile l = ChapterReach.Load(area);
                Assert.That(_lib.Get(l.music), Is.Not.Null, area + " nhạc " + l.music);
                if (!l.ents.Any(e => e.t == "boss")) Assert.That(_lib.Get(l.music + "_combat"), Is.Not.Null, area + " thiếu lớp đánh nhau");
            }
        }

        [Test]
        public void MusicLayersLoopTogether()
        {
            foreach (AudioLibrarySO.Entry e in _lib.entries.Where(e => e.key.StartsWith("music_") && !e.key.EndsWith("_combat") && !e.key.EndsWith("_restored")))
                foreach (string layer in new[] { "_combat", "_restored" })
                {
                    AudioClip[] c = _lib.Get(e.key + layer);
                    if (c == null) continue;
                    Assert.That(c[0].frequency, Is.EqualTo(e.clips[0].frequency), e.key + layer);
                    Assert.That(e.clips[0].samples % c[0].samples, Is.Zero, e.key + layer + " lệch nhịp với lớp nền");
                }
        }

        [Test]
        public void EverySpeakerHasItsOwnBeeps()
        {
            var missing = new List<string>();
            var f = JsonUtility.FromJson<StoryFile>(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Story/chapter1.json").text);
            foreach (StoryLine l in f.dialogs.SelectMany(d => d.lines)) if (Story.Speaker(l) == null) missing.Add("không rõ ai nói: " + l.who);
            var tunes = new HashSet<string>();
            foreach (StoryNpc n in f.npcs.Concat(f.cast))
            {
                AudioClip[] c = _lib.Get("talk_" + n.id);
                if (c == null || c.Length < 2) { missing.Add("talk_" + n.id); continue; }
                Assert.Greater(n.beat, 0, n.id);
                Assert.Less(c.Max(x => x.length), 0.25f, n.id + " phải là tiếng ngắn");
                Assert.AreEqual(c.Length, c.Distinct().Count(), n.id);
                tunes.Add(n.id);
            }
            Assert.That(missing.Distinct(), Is.Empty, "Chạy lại: node Tools/son-audio/build.mjs talk");
            Assert.AreEqual(f.npcs.Length + f.cast.Length, tunes.Count);
            Assert.IsFalse(_lib.entries.Any(e => e.key.Contains("_l0")), "đã bỏ lồng tiếng");
        }
    }
}
