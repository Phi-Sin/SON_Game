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
    /// <summary>Một vũ khí SON đã có: bậc và nguyên tố đang khảm.</summary>
    [Serializable]
    public class WeaponSave
    {
        public string id;
        public int tier = 1;
        public int element = (int)ElementType.Hoa;
    }

    /// <summary>Dữ liệu một lần chơi, ghi ra JSON khi chạm Đài Hoa Nhụy.</summary>
    [Serializable]
    public class SaveData
    {
        public const int Current = 2;
        public int version = Current;
        public string area = "LongThan";
        /// <summary>Đài Hoa đã lưu (id đài) hoặc tên điểm vào khu.</summary>
        public string point = "start";
        public List<string> flags = new List<string>();
        public List<string> itemIds = new List<string>();
        public List<int> itemCounts = new List<int>();
        public int abilities = (int)Ability.Dash;
        public int elements = 1 << (int)ElementType.Hoa;
        public int flaskMax = 3;
        /// <summary>Save bản 1: bậc của vũ khí duy nhất. Chỉ đọc để chuyển sang <see cref="weapons"/>.</summary>
        public int weaponTier = 1;
        public List<WeaponSave> weapons = new List<WeaponSave>();
        public string melee = "kiem";
        public string ranged = "cung";
        /// <summary>Bậc sáu món giáp theo thứ tự GearSlot.</summary>
        public int[] gear = { 1, 1, 1, 1, 1, 1 };
        /// <summary>Bậc năm Ấn Ngũ Hành, theo số của ElementType.</summary>
        public int[] seals = { 1, 1, 1, 1, 1, 1 };
        /// <summary>Số thuốc và bẫy đang mang, theo thứ tự CraftingSO.tools.</summary>
        public int[] tools = new int[ToolKinds];
        /// <summary>Món nằm ở phím 1..4.</summary>
        public int[] quick = { 0, 1, 4, 6 };
        public const int ToolKinds = 7;
        /// <summary>Phần bản đồ đã đi qua của từng khu.</summary>
        public List<AreaFog> fog = new List<AreaFog>();
        public float playTime;
        public int deaths;

        public WeaponSave Weapon(string id)
        {
            for (int i = 0; i < weapons.Count; i++) if (weapons[i].id == id) return weapons[i];
            return null;
        }

        /// <summary>Thêm phần còn thiếu (chơi mới, save bản 1) để phần còn lại của game luôn có đủ dữ liệu.</summary>
        public void Upgrade()
        {
            if (fog == null) fog = new List<AreaFog>();
            if (weapons == null) weapons = new List<WeaponSave>();
            if (gear == null || gear.Length != 6) gear = new[] { 1, 1, 1, 1, 1, 1 };
            if (seals == null || seals.Length != 6) seals = new[] { 1, 1, 1, 1, 1, 1 };
            if (tools == null || tools.Length != ToolKinds) tools = new int[ToolKinds];
            if (quick == null || quick.Length != 4) quick = new[] { 0, 1, 4, 6 };
            if (Weapon("kiem") == null)
            {
                // save cũ: đền đã mở thì dịch chuyển được rồi, giữ nguyên quyền đó
                for (int i = flags.Count - 1; i >= 0; i--) if (flags[i].StartsWith("shrine_")) flags.Add("rebuilt_" + flags[i].Substring(7));
                weapons.Add(new WeaponSave { id = "kiem", tier = Mathf.Max(1, weaponTier) });
                if (weaponTier >= 2 && !flags.Contains("own_goblin_heart")) flags.Add("own_goblin_heart"); // tim đã dùng ở lò rèn cũ
            }
            // save cũ đã hạ boss đầu tiên thì cũng được khảm nguyên tố
            if (flags.Contains("boss_goblin") && !flags.Contains(WorldState.Inlay)) flags.Add(WorldState.Inlay);
            if (Weapon("cung") == null) weapons.Add(new WeaponSave { id = "cung" });
            if (Weapon(melee) == null) melee = "kiem";
            if (Weapon(ranged) == null) ranged = "cung";
            version = Current;
        }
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
        /// <summary>Đã hạ boss đầu tiên: tự khảm nguyên tố vào vũ khí ở đền phép.</summary>
        public const string Inlay = "inlay_open";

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
                d.Upgrade();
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
