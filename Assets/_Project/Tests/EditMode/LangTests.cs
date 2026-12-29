using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SON.Chapter;
using UnityEditor;
using UnityEngine;

namespace SON.Tests
{
    /// <summary>P4-12: bản tiếng Anh không sót chữ nào người chơi nhìn thấy.</summary>
    public class LangTests
    {
        static bool Vietnamese(string s) => s.Any(c => c >= 'À' && c <= 'ỹ' && c != '×' && c != '÷' && c < 0x2000);

        static void Check(IEnumerable<(string where, string text)> all)
        {
            var bad = new List<string>();
            int n = 0;
            foreach ((string where, string text) in all)
            {
                n++;
                string en = Lang.ToEnglish(text);
                if (Vietnamese(en)) bad.Add(where + ": " + en);
            }
            Assert.Greater(n, 20);
            Assert.IsEmpty(bad, bad.Count + " chỗ còn tiếng Việt:\n" + string.Join("\n", bad.Take(40)));
        }

        [Test]
        public void EveryStoryLineHasWholeSentenceEnglish()
        {
            var missing = new List<string>();
            foreach (Match m in Regex.Matches(ChapterContentSO.Current.story.text, "\"(text|title|name|hint|label|who|question)\": ?\"((?:[^\"\\\\]|\\\\.)*)\""))
            {
                string s = Regex.Unescape(m.Groups[2].Value);
                if (Vietnamese(s) && !Lang.Has(s)) missing.Add(s);
            }
            Assert.IsEmpty(missing, string.Join("\n", missing.Take(20)));
        }

        [Test]
        public void EnglishKeepsKeysAndCutMarks()
        {
            foreach (Match m in Regex.Matches(ChapterContentSO.Current.story.text, "\"text\": ?\"((?:[^\"\\\\]|\\\\.)*)\""))
            {
                string vi = Regex.Unescape(m.Groups[1].Value), en = Lang.ToEnglish(vi);
                CollectionAssert.AreEquivalent(Regex.Matches(vi, "{[A-Z]+}").Select(x => x.Value), Regex.Matches(en, "{[A-Z]+}").Select(x => x.Value), vi);
                Assert.AreEqual(vi.Count(c => c == '|'), en.Count(c => c == '|'), vi);
            }
        }

        /// <summary>Mọi chuỗi trong mã giao diện, kể cả mẩu câu ghép.</summary>
        [Test]
        public void EveryUiStringHasEnglish()
        {
            IEnumerable<(string, string)> Read()
            {
                foreach (string f in Directory.GetFiles("Assets/_Project/Scripts/Chapter", "*.cs"))
                {
                    string name = Path.GetFileNameWithoutExtension(f);
                    if (name == "PerfTour" || name == "Lang") continue;
                    int line = 0;
                    foreach (string raw in File.ReadLines(f))
                    {
                        line++;
                        if (raw.Contains("[Tooltip(") || raw.Contains("[Header(") || raw.Contains("Debug.Log") || raw.TrimStart().StartsWith("//")) continue;
                        foreach (Match m in Regex.Matches(raw, "\\$?\"((?:[^\"\\\\]|\\\\.)*)\""))
                        {
                            string s = m.Groups[1].Value.Replace("\\n", "\n");
                            if (m.Value[0] == '$') s = s.Replace("{{", "{").Replace("}}", "}");
                            if (Vietnamese(s) && s != "Tiếng Việt") yield return (name + ":" + line, s); // tên ngôn ngữ viết bằng chính nó
                        }
                    }
                }
            }
            Check(Read());
        }

        /// <summary>Tên vật phẩm, vũ khí, quái, boss, khu trong dữ liệu.</summary>
        [Test]
        public void EveryDataNameHasEnglish()
        {
            var shown = new HashSet<string> { "displayName", "description", "source", "title", "stat", "perk", "name", "weakHint", "openHint", "downTitle", "rewardTitle", "armorLabel" };
            IEnumerable<(string, string)> Read()
            {
                foreach (string g in AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/_Project/Data", "Assets/_Project/Resources" }))
                {
                    var o = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(g));
                    if (o == null) continue;
                    SerializedProperty p = new SerializedObject(o).GetIterator();
                    while (p.Next(true))
                        if (p.propertyType == SerializedPropertyType.String && shown.Contains(p.name) && !(o.name.StartsWith("Enemy_") && p.depth > 0) && Vietnamese(p.stringValue)) yield return (o.name + "." + p.name, p.stringValue);
                }
            }
            Check(Read());
        }

        /// <summary>Tên khu, tên trận và thông báo cổng nằm trong scene.</summary>
        [Test]
        public void EverySceneTitleHasEnglish()
        {
            IEnumerable<(string, string)> Read()
            {
                foreach (string f in Directory.GetFiles("Assets/_Project/Scenes", "Ch*.unity", SearchOption.AllDirectories))
                    foreach (Match m in Regex.Matches(File.ReadAllText(f), "^\\s+(?:- )?(title|openNotice|label|prompt|notice): \"((?:[^\"\\\\]|\\\\.)*)\"", RegexOptions.Multiline))
                    {
                        string s = Regex.Unescape(Regex.Replace(m.Groups[2].Value, "\\\\?\\r?\\n\\s*", " ").Replace("\\ ", " "));
                        if (Vietnamese(s)) yield return (Path.GetFileNameWithoutExtension(f), s);
                    }
            }
            Check(Read());
        }
    }
}
