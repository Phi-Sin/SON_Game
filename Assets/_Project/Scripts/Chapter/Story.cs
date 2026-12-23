using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Chapter
{
    [Serializable] public class StoryLine { public string who; public string text; }
    [Serializable] public class StoryDialog { public string id; public StoryLine[] lines; }
    [Serializable] public class StoryText { public string id; public string text; }
    /// <summary>Một lượt nói: có cờ <see cref="need"/>, chưa có cờ <see cref="unless"/> thì dùng; nói xong bật cờ <see cref="set"/>.</summary>
    [Serializable] public class StoryTalk { public string need; public string unless; public string dialog; public string set; }
    [Serializable] public class StoryNpc { public string id; public string name; public StoryTalk[] talks; }
    [Serializable] public class StoryStep { public string text; public string done; }
    [Serializable] public class StoryQuest { public string id; public string title; public string start; public StoryStep[] steps; }
    [Serializable] public class StoryShot { public string shot; public string text; }

    [Serializable]
    public class StoryFile
    {
        public StoryShot[] intro, ending;
        public StoryText[] texts;
        public StoryDialog[] dialogs;
        public StoryNpc[] npcs;
        public StoryQuest[] quests;
    }

    /// <summary>Lời thoại, bảng chỉ dẫn, nhiệm vụ của chương 1, đọc từ <c>Data/Story/chapter1.json</c>.</summary>
    [NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public static class Story
    {
        static StoryFile s_file;
        static readonly Dictionary<string, string> s_texts = new Dictionary<string, string>(64);
        static readonly Dictionary<string, StoryDialog> s_dialogs = new Dictionary<string, StoryDialog>(32);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_file = null;

        public static StoryFile File
        {
            get
            {
                if (s_file != null) return s_file;
                ChapterContentSO c = ChapterContentSO.Current;
                s_file = c != null && c.story != null ? JsonUtility.FromJson<StoryFile>(c.story.text) : new StoryFile();
                s_texts.Clear();
                s_dialogs.Clear();
                if (s_file.texts != null) foreach (var t in s_file.texts) s_texts[t.id] = t.text;
                if (s_file.dialogs != null) foreach (var d in s_file.dialogs) s_dialogs[d.id] = d;
                return s_file;
            }
        }

        public static string Text(string id) => File != null && id != null && s_texts.TryGetValue(id, out string t) ? t : id;
        public static StoryDialog Dialog(string id) => File != null && id != null && s_dialogs.TryGetValue(id, out var d) ? d : null;

        public static StoryNpc Npc(string id)
        {
            if (File.npcs != null) foreach (var n in s_file.npcs) if (n.id == id) return n;
            return null;
        }

        /// <summary>Lượt nói đầu tiên khớp cờ hiện tại.</summary>
        public static StoryTalk Pick(StoryNpc npc)
        {
            if (npc?.talks == null) return null;
            foreach (var t in npc.talks)
                if ((string.IsNullOrEmpty(t.need) || WorldState.Has(t.need)) && (string.IsNullOrEmpty(t.unless) || !WorldState.Has(t.unless))) return t;
            return null;
        }

        public static bool Started(StoryQuest q)
        {
            if (string.IsNullOrEmpty(q.start)) return true;
            foreach (string f in q.start.Split('|')) if (WorldState.Has(f)) return true;
            return false;
        }

        /// <summary>Bước đang làm; −1 nếu đã xong hết.</summary>
        public static int CurrentStep(StoryQuest q)
        {
            for (int i = 0; i < q.steps.Length; i++) if (!WorldState.Has(q.steps[i].done)) return i;
            return -1;
        }

        /// <summary>Đổi {J}, {SPACE}... thành tên phím tô màu.</summary>
        public static string Keys(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf('{') < 0) return s;
            return s.Replace("{", "<color=#ffd36a><b>[").Replace("}", "]</b></color>");
        }
    }
}
