using System;
using SON.Core;

namespace SON.Chapter
{
    /// <summary>
    /// Một vùng nguyên tố của hành trình: các khu, cờ tiến trình, lời kết. Chương dựng xong khu nào thì khai ở đây,
    /// luồng game, diện mạo khu, cổng ra và các bộ dựng trong Editor đều đọc chung bảng này.
    /// </summary>
    public sealed class Realm
    {
        public string Id, Title, Subtitle;
        public int Chapter;
        public ElementType Element;
        public string[] Areas = Array.Empty<string>();
        /// <summary>Boss vùng đã ngã.</summary>
        public string BossFlag;
        /// <summary>Đã cầm Lõi của vùng.</summary>
        public string CoreFlag;
        /// <summary>Lõi đã về, đất hồi sinh.</summary>
        public string RestoredFlag;
        /// <summary>Nói xong đoạn này là hết chương.</summary>
        public string EndDialog;
        public string DoneFlag => "chapter" + Chapter + "_done";
        /// <summary>Câu báo khi định rời khu mà chưa lấy Lõi.</summary>
        public string CoreLeft;
        /// <summary>Lời ở bảng hết chương.</summary>
        public string EndText;
        public string Restored => RestoredFlag;
        public string ScenePrefix => "Ch" + Chapter + "_";
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // bảng hằng
    public static class Realms
    {
        public static readonly Realm Kim = new Realm
        {
            Id = "kim", Chapter = 1, Title = "Tiếng Vang Kim Loại", Subtitle = "Chương 1", Element = ElementType.Kim,
            Areas = new[] { "LongThan", "DatHoang", "NgoaiO", "XuongGiaKim", "ThuVien", "KhoVuKhi", "DaiTanTich", "LoPhanUng" },
            BossFlag = "boss_goblin", CoreFlag = "core_kim", RestoredFlag = "kim_restored", EndDialog = "oru_5",
            CoreLeft = "Lõi Kim vẫn còn ở phía sau", EndText = "Lõi Kim đã trở về. Cánh hoa đầu tiên lại sáng.",
        };

        public static readonly Realm Moc = new Realm
        {
            Id = "moc", Chapter = 2, Title = "Khu Rừng Quên Mùa", Subtitle = "Chương 2", Element = ElementType.Moc,
            Areas = new[] { "DongCo", "BiaRung", "RungGia", "ReCo", "LongCay" },
            BossFlag = "boss_vien", CoreFlag = "core_moc", RestoredFlag = "moc_restored", EndDialog = "mien_moc_end",
            CoreLeft = "Lõi Mộc vẫn còn ở phía sau", EndText = "Lõi Mộc đã trở về. Khu rừng nhớ lại bốn mùa của nó.",
        };

        public static readonly Realm[] All = { Kim, Moc };

        /// <summary>Vùng chứa khu; khu lạ thì coi như vùng đầu.</summary>
        public static Realm Of(string area)
        {
            foreach (Realm r in All) if (Array.IndexOf(r.Areas, area) >= 0) return r;
            return Kim;
        }

        public static Realm OfCore(string flag)
        {
            foreach (Realm r in All) if (r.CoreFlag == flag) return r;
            return null;
        }

        public static string SceneOf(string area) => Of(area).ScenePrefix + area;
        /// <summary>Scene khu chơi ("Ch1_DatHoang"...), để phân biệt với phòng test.</summary>
        public static bool IsAreaScene(string scene) => scene != null && scene.Length > 4 && scene.StartsWith("Ch") && char.IsDigit(scene[2]) && scene[3] == '_';
        public static string AreaOfScene(string scene) => scene.Substring(4);
        /// <summary>Thứ tự của khu trong cả hành trình.</summary>
        public static int Order(string area)
        {
            int n = 0;
            foreach (Realm r in All) { int i = Array.IndexOf(r.Areas, area); if (i >= 0) return n + i; n += r.Areas.Length; }
            return 999;
        }

        /// <summary>Số cánh hoa đã sáng lại (0..5).</summary>
        public static int Petals
        {
            get { int n = 0; foreach (Realm r in All) if (WorldState.Has(r.RestoredFlag)) n++; return n; }
        }
    }
}
