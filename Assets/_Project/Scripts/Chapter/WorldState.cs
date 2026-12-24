using System;
using System.Collections.Generic;
using System.IO;
using SON.Core;
using SON.Progression;
using SON.Traversal;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Dữ liệu một lần chơi, ghi ra JSON khi chạm Đài Hoa Nhụy.</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public string area = "LongThan";
        /// <summary>Đài Hoa đã lưu (id đài) hoặc tên điểm vào khu.</summary>
        public string point = "start";
        public List<string> flags = new List<string>();
        public List<string> itemIds = new List<string>();
        public List<int> itemCounts = new List<int>();
        public int abilities = (int)Ability.Dash;
        public int elements = 1 << (int)ElementType.Hoa;
        public int flaskMax = 3;
        public int weaponTier = 1;
        public float playTime;
        public int deaths;
    }

    /// <summary>
    /// Trạng thái thế giới của lần chơi hiện tại: cờ (cổng đã mở, bia đã đọc, nhiệm vụ xong...), bình hoa, bậc vũ khí.
    /// Ghi / đọc save ở <c>persistentDataPath/son_save.json</c>.
    /// </summary>
    [NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public static class WorldState
    {
        /// <summary>Boss vùng Kim đã bị hạ và Lõi Kim đã về: đất hoang hồi sinh giai đoạn 1.</summary>
        public const string Restored = "kim_restored";

        static readonly HashSet<string> s_flags = new HashSet<string>();
        /// <summary>Cây, đá, thú đã lấy trong phiên chơi này. Không ghi vào save: thoát ra menu rồi vào lại thì chúng mọc lại.</summary>
        static readonly HashSet<string> s_taken = new HashSet<string>();
        public static SaveData Data { get; private set; } = new SaveData();
        /// <summary>Cờ vừa bật.</summary>
        public static event Action<string> FlagSet;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_flags.Clear();
            s_taken.Clear();
            Data = new SaveData();
            FlagSet = null;
        }

        /// <summary>Test đổi chỗ lưu để không đụng save thật của người chơi.</summary>
        public static string PathOverride { get; set; }
        public static string SavePath => PathOverride ?? Path.Combine(Application.persistentDataPath, "son_save.json");
        public static bool HasSave => File.Exists(SavePath);

        public static IEnumerable<string> Flags => s_flags;
        public static bool Has(string flag) => !string.IsNullOrEmpty(flag) && s_flags.Contains(flag);

        public static void Set(string flag)
        {
            if (string.IsNullOrEmpty(flag) || !s_flags.Add(flag)) return;
            FlagSet?.Invoke(flag);
        }

        public static bool Taken(string node) => s_taken.Contains(node);
        public static void Take(string node) => s_taken.Add(node);

        public static void NewGame()
        {
            s_taken.Clear();
            s_flags.Clear();
            Data = new SaveData();
        }

        public static bool Load()
        {
            if (!HasSave) return false;
            try
            {
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                if (d == null || string.IsNullOrEmpty(d.area)) return false;
                Data = d;
                s_taken.Clear();
                s_flags.Clear();
                foreach (string f in d.flags) s_flags.Add(f);
                return true;
            }
            catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[SON] Không đọc được save ({e.Message}).");
                return false;
            }
        }

        public static bool Save(string area, string point)
        {
            Data.area = area;
            Data.point = point;
            Data.flags.Clear();
            Data.flags.AddRange(s_flags);
            Data.itemIds.Clear();
            Data.itemCounts.Clear();
            PlayerInventory inv = PlayerInventory.Current;
            if (inv != null)
                for (int i = 0; i < inv.KindCount; i++)
                {
                    Data.itemIds.Add(inv.KindAt(i).id);
                    Data.itemCounts.Add(inv.CountAt(i));
                }
            if (PlayerAbilities.Current != null && PlayerAbilities.Current.Set != null)
            {
                Data.abilities = (int)PlayerAbilities.Current.Set.Abilities;
                Data.elements = PlayerAbilities.Current.Set.ElementMask;
            }
            try
            {
                string tmp = SavePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(Data, true));
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(tmp, SavePath);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[SON] Không ghi được save ({e.Message}).");
                return false;
            }
        }
    }
}
