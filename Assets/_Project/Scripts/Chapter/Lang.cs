using System;
using System.Collections.Generic;
using System.Text;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Tiếng Việt là bản gốc; tiếng Anh tra theo câu gốc (Data/Story/english.json, soạn ở Tools/son-lang).
    /// Câu ghép từ nhiều mẩu ("Nâng lên " + tên) thì thay từng mẩu dài nhất tìm thấy.
    /// </summary>
    [NoAutoStaticsCleanup] // tự dọn trong ResetStatics
    public static class Lang
    {
        [Serializable] class Table { public string[] vi, en; }

        const string Saved = "son.lang";
        const int CacheMax = 1024;
        static Dictionary<string, string> s_map, s_cache;
        static Dictionary<char, List<string>> s_heads;
        static bool? s_english;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_map = s_cache = null; s_heads = null; s_english = null; }

        public static bool English
        {
            get => s_english ??= PlayerPrefs.GetInt(Saved, 0) == 1;
            set { if (English == value) return; s_english = value; PlayerPrefs.SetInt(Saved, value ? 1 : 0); KeyMap.Refresh(); }
        }

        static bool Load()
        {
            if (s_map != null) return true;
            TextAsset file = ChapterContentSO.Current != null ? ChapterContentSO.Current.english : null;
            if (file == null) return false;
            Table t = JsonUtility.FromJson<Table>(file.text);
            s_map = new Dictionary<string, string>(t.vi.Length * 2);
            s_cache = new Dictionary<string, string>(256);
            s_heads = new Dictionary<char, List<string>>();
            for (int i = 0; i < t.vi.Length; i++)
            {
                Add(t.vi[i], t.en[i]);
                if (t.vi[i].IndexOf('|') < 0) continue;
                // "tên|mô tả" được tách ra trước khi hiện, nên mỗi nửa cũng là một câu
                string[] a = t.vi[i].Split('|'), b = t.en[i].Split('|');
                for (int k = 0; k < a.Length; k++) Add(a[k], b[k]);
            }
            foreach (List<string> l in s_heads.Values) l.Sort((x, y) => y.Length - x.Length);
            return true;
        }

        static void Add(string vi, string en)
        {
            if (vi.Length == 0 || !s_map.TryAdd(vi, en)) return;
            if (!s_heads.TryGetValue(vi[0], out List<string> l)) s_heads[vi[0]] = l = new List<string>();
            l.Add(vi);
        }

        /// <summary>Câu này có bản tiếng Anh nguyên câu không (dùng cho test).</summary>
        public static bool Has(string vi) => Load() && s_map.ContainsKey(vi);

        public static string T(string vi)
        {
            return English ? ToEnglish(vi) : vi;
        }

        public static string ToEnglish(string vi)
        {
            if (string.IsNullOrEmpty(vi) || !Load()) return vi;
            if (s_map.TryGetValue(vi, out string en) || s_cache.TryGetValue(vi, out en)) return en;
            if (s_cache.Count >= CacheMax) s_cache.Clear();
            return s_cache[vi] = Pieces(vi);
        }

        static string Pieces(string s)
        {
            StringBuilder b = null;
            int from = 0;
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '<') { int e = s.IndexOf('>', i); if (e > 0) { i = e; continue; } } // thẻ màu, cỡ chữ
                if (i > 0 && char.IsLetterOrDigit(s[i]) && char.IsLetterOrDigit(s[i - 1]) || !s_heads.TryGetValue(s[i], out List<string> l)) continue;
                for (int k = 0; k < l.Count; k++)
                {
                    string w = l[k];
                    int end = i + w.Length;
                    if (end > s.Length || end < s.Length && char.IsLetterOrDigit(s[end]) && char.IsLetterOrDigit(w[w.Length - 1]) || string.CompareOrdinal(s, i, w, 0, w.Length) != 0) continue;
                    b ??= new StringBuilder(s.Length + 32);
                    b.Append(s, from, i - from).Append(s_map[w]);
                    from = end;
                    i = end - 1;
                    break;
                }
            }
            return b == null ? s : b.Append(s, from, s.Length - from).ToString();
        }
    }
}
