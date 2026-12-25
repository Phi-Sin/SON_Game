using System.Collections.Generic;
using SON.Progression;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Quà và giá trong lời thoại, viết "kim_ore 6,cao 2,flask 1": id nguyên liệu, id đồ nghề, hoặc flask (thêm Bình Nhựa Hoa).</summary>
    [NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public static class Rewards
    {
        struct Item { public ResourceSO res; public int tool, count; public bool flask; }
        static readonly Dictionary<string, Item[]> s_parsed = new Dictionary<string, Item[]>(32);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_parsed.Clear();

        static Item[] Parse(string s)
        {
            if (s_parsed.TryGetValue(s, out Item[] done)) return done;
            string[] parts = s.Split(',');
            var list = new List<Item>(parts.Length);
            foreach (string p in parts)
            {
                string[] w = p.Trim().Split(' ');
                var i = new Item { tool = -1, count = w.Length > 1 ? int.Parse(w[1]) : 1, flask = w[0] == "flask" };
                if (!i.flask)
                {
                    i.res = ChapterContentSO.Current.Resource(w[0]);
                    if (i.res == null) i.tool = System.Array.FindIndex(CraftingSO.Current.tools, t => t.id == w[0]);
                    if (i.res == null && i.tool < 0) { Debug.LogError($"[SON] Lời thoại nhắc món lạ '{w[0]}'"); continue; }
                }
                list.Add(i);
            }
            return s_parsed[s] = list.ToArray();
        }

        /// <summary>Mọi món trong chuỗi đều có thật (test dùng).</summary>
        public static bool Valid(string s) => string.IsNullOrEmpty(s) || Parse(s).Length == s.Split(',').Length;

        public static bool Has(string cost)
        {
            if (string.IsNullOrEmpty(cost)) return true;
            PlayerInventory bag = PlayerInventory.Current;
            if (bag == null) return false;
            foreach (Item i in Parse(cost)) if (i.res != null && bag.Count(i.res) < i.count) return false;
            return true;
        }

        public static void Pay(string cost)
        {
            if (string.IsNullOrEmpty(cost) || PlayerInventory.Current == null) return;
            foreach (Item i in Parse(cost)) if (i.res != null) PlayerInventory.Current.Spend(i.res, i.count);
        }

        public static void Give(string gift)
        {
            if (string.IsNullOrEmpty(gift)) return;
            foreach (Item i in Parse(gift))
            {
                if (i.flask) { WorldState.Data.flaskMax += i.count; FlaskBelt.Refill(); ChapterUI.Toast("Thêm một Bình Nhựa Hoa"); }
                else if (i.res != null) { if (PlayerInventory.Current != null) PlayerInventory.Current.Add(i.res, i.count); }
                else
                {
                    CraftingSO c = CraftingSO.Current;
                    int[] bag = WorldState.Data.tools;
                    bag[i.tool] = Mathf.Min(c.toolMax, bag[i.tool] + i.count);
                    ChapterUI.Toast($"Nhận {c.tools[i.tool].displayName} ×{i.count}");
                }
            }
            AudioDirector.Play("pickup_ore");
        }
    }
}
