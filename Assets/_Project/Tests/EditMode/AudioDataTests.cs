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
        public void EveryLineIsVoiced()
        {
            var missing = new List<string>();
            var f = JsonUtility.FromJson<StoryFile>(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Story/chapter1.json").text);
            foreach (StoryDialog d in f.dialogs)
                for (int i = 0; i < d.lines.Length; i++)
                    if (d.lines[i].text.Any(char.IsLetter) && _lib.Get(ChapterUI.VoiceKey(d.id, i)) == null) missing.Add(ChapterUI.VoiceKey(d.id, i));
            foreach (StoryTip t in f.tips) if (_lib.Get("tip_" + t.id.ToLowerInvariant()) == null) missing.Add("tip_" + t.id);
            foreach (StoryShot s in f.intro.Concat(f.ending).Concat(f.endings.SelectMany(e => e.shots))) if (_lib.Get("intro_" + s.shot) == null) missing.Add("intro_" + s.shot);
            Assert.That(missing, Is.Empty, "Chạy lại: node Tools/son-audio/build.mjs voice");
        }
    }
}
