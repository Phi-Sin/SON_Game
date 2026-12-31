using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Một câu thoại. <see cref="face"/> chỉ cần khi tên hiển thị khác tên nhân vật (vd. "???").</summary>
    [Serializable] public class StoryLine { public string who; public string text; public string face; }
    [Serializable] public class StoryDialog { public string id; public StoryLine[] lines; }
    [Serializable] public class StoryText { public string id; public string text; }
    /// <summary>
    /// Một lượt nói. Dùng khi có đủ cờ <see cref="need"/> (nhiều cờ cách nhau bằng |), chưa có cờ nào trong <see cref="unless"/> và túi đủ <see cref="cost"/>
    /// (vd. "co_tro 2,da_den 1"). Nói xong: trừ cost, trao <see cref="gift"/>, bật cờ <see cref="set"/>, rồi hỏi <see cref="quiz"/> hoặc diễn <see cref="scene"/>.
    /// </summary>
    [Serializable] public class StoryTalk { public string need, unless, cost, dialog, set, gift, quiz, scene; }
    /// <summary>Nhân vật: <see cref="id"/> cũng là tên sheet hình (npc_id_idle) và chân dung (face_id) và bộ tiếng tít (talk_id); cứ <see cref="beat"/> chữ kêu một tiếng.</summary>
    [Serializable] public class StoryNpc { public string id; public string name; public int beat = 2; public StoryTalk[] talks; }
    [Serializable] public class StoryStep { public string text; public string done; public string hint; }
    [Serializable] public class StoryQuest { public string id; public string title; public string giver; public string start; public StoryStep[] steps; }
    [Serializable] public class StoryShot { public string shot; public string text; }
    /// <summary>Câu Lép tự nói. when: "" (vào khu được wait giây), low, died, idle, long, zone. repeat = nói lại được sau một lúc.</summary>
    [Serializable] public class StoryTip { public string id, area, need, unless, when, text; public float wait; public bool repeat; }
    [Serializable] public class StoryQuiz { public string id, title, question, ok, bad, set, gift; public string[] options; public int right; }
    /// <summary>Một nhịp của phân cảnh; nghĩa của từng <see cref="act"/> ở <see cref="StoryDirector"/>.</summary>
    [Serializable] public class StoryBeat { public string act, who, key, text; public float x, y, t, k; }
    [Serializable] public class StoryScene { public string id; public StoryBeat[] beats; }

    [Serializable] public class StoryEnding { public string id; public StoryShot[] shots; }

    [Serializable]
    public class StoryFile
    {
        public StoryShot[] intro, ending;
        public StoryText[] texts;
        public StoryDialog[] dialogs;
        public StoryNpc[] npcs;
        /// <summary>Người nói không phải NPC: SON, người kể (<c>ke</c>) và các boss.</summary>
        public StoryNpc[] cast;
        public StoryQuest[] quests;
        public StoryTip[] tips;
        public StoryQuiz[] quizzes;
        public StoryScene[] scenes;
        /// <summary>Phim kết của các vùng sau vùng đầu; id là <see cref="Realm.Id"/>.</summary>
        public StoryEnding[] endings;
    }

    /// <summary>Lời thoại, bảng chỉ dẫn, nhiệm vụ, phân cảnh của chương 1, đọc từ <c>Data/Story/chapter1.json</c>.</summary>
    [NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public static class Story
    {
        static StoryFile s_file;
        static readonly Dictionary<string, string> s_texts = new Dictionary<string, string>(64);
        static readonly Dictionary<string, StoryDialog> s_dialogs = new Dictionary<string, StoryDialog>(64);
        static readonly Dictionary<string, StoryScene> s_scenes = new Dictionary<string, StoryScene>(32);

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
                s_scenes.Clear();
                if (s_file.texts != null) foreach (var t in s_file.texts) s_texts[t.id] = t.text;
                if (s_file.dialogs != null) foreach (var d in s_file.dialogs) s_dialogs[d.id] = d;
                if (s_file.scenes != null) foreach (var s in s_file.scenes) s_scenes[s.id] = s;
                return s_file;
            }
        }

        public static string Text(string id) => File != null && id != null && s_texts.TryGetValue(id, out string t) ? t : id;
        public static StoryDialog Dialog(string id) => File != null && id != null && s_dialogs.TryGetValue(id, out var d) ? d : null;
        public static StoryScene Scene(string id) => File != null && id != null && s_scenes.TryGetValue(id, out var s) ? s : null;

        static int s_memories;
        /// <summary>Số Mảnh Hồi Ức của cả hành trình, không tính tấm bia mở đầu.</summary>
        public static int Memories { get { if (s_memories == 0 && File != null) while (s_texts.ContainsKey("stele" + (s_memories + 1))) s_memories++; return s_memories; } }
        public static int MemoriesRead { get { int n = 0; for (int i = 1; i <= Memories; i++) if (WorldState.Has("stele_" + i)) n++; return n; } }
        /// <summary>Đọc đủ thì mở đường tới kết thúc thật.</summary>
        public static void CheckMemories() { if (Memories > 0 && MemoriesRead == Memories) WorldState.Set("memory_all"); }

        public static StoryShot[] Ending(string realm)
        {
            if (File.endings != null) foreach (var e in s_file.endings) if (e.id == realm) return e.shots;
            return s_file.ending;
        }

        public static StoryNpc Npc(string id)
        {
            if (File.npcs != null) foreach (var n in s_file.npcs) if (n.id == id) return n;
            if (s_file.cast != null) foreach (var n in s_file.cast) if (n.id == id) return n;
            return null;
        }

        /// <summary>Nhân vật theo tên hiển thị trong câu thoại.</summary>
        public static StoryNpc Named(string name)
        {
            if (File.npcs != null) foreach (var n in s_file.npcs) if (n.name == name) return n;
            if (s_file.cast != null) foreach (var n in s_file.cast) if (n.name == name) return n;
            return null;
        }

        /// <summary>Ai nói câu này: <c>face</c> thắng tên hiển thị (nhân vật lạ hiện tên ???).</summary>
        public static StoryNpc Speaker(StoryLine l) => string.IsNullOrEmpty(l.face) ? Named(l.who) : Npc(l.face);

        public static StoryQuiz Quiz(string id)
        {
            if (File.quizzes != null) foreach (var q in s_file.quizzes) if (q.id == id) return q;
            return null;
        }

        static readonly char[] Bar = { '|' };

        /// <summary>Có đủ mọi cờ trong <paramref name="need"/> và không có cờ nào trong <paramref name="unless"/>.</summary>
        public static bool Match(string need, string unless)
        {
            if (!string.IsNullOrEmpty(need))
            {
                if (need.IndexOf('|') < 0) { if (!WorldState.Has(need)) return false; }
                else foreach (string f in need.Split(Bar)) if (!WorldState.Has(f)) return false;
            }
            if (string.IsNullOrEmpty(unless)) return true;
            if (unless.IndexOf('|') < 0) return !WorldState.Has(unless);
            foreach (string f in unless.Split(Bar)) if (WorldState.Has(f)) return false;
            return true;
        }

        /// <summary>Lượt nói đầu tiên khớp cờ và túi đồ hiện tại.</summary>
        public static StoryTalk Pick(StoryNpc npc)
        {
            if (npc?.talks == null) return null;
            foreach (var t in npc.talks) if (Match(t.need, t.unless) && Rewards.Has(t.cost)) return t;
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
            // bước cuối xong là cả nhiệm vụ xong, kể cả khi người chơi đi tắt qua bước giữa
            if (WorldState.Has(q.steps[q.steps.Length - 1].done)) return -1;
            for (int i = 0; i < q.steps.Length; i++) if (!Match(q.steps[i].done, null)) return i;
            return -1;
        }

        /// <summary>Đổi {J}, {SPACE}... thành tên phím thật của thiết bị đang dùng, tô màu.</summary>
        public static string Keys(string s)
        {
            return KeyMap.Resolve(Lang.T(s));
        }
    }
}
