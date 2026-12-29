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
        /// <summary>Các khu theo thứ tự đi; đền thử thách đứng áp chót, sân boss luôn ở cuối.</summary>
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
            Areas = new[] { "LongThan", "DatHoang", "NgoaiO", "XuongGiaKim", "ThuVien", "KhoVuKhi", "DaiTanTich", "DenKim", "LoPhanUng" },
            BossFlag = "boss_goblin", CoreFlag = "core_kim", RestoredFlag = "kim_restored", EndDialog = "oru_5",
            CoreLeft = "Lõi Kim vẫn còn ở phía sau", EndText = "Lõi Kim đã trở về. Cánh hoa đầu tiên lại sáng.",
        };

        public static readonly Realm Moc = new Realm
        {
            Id = "moc", Chapter = 2, Title = "Khu Rừng Quên Mùa", Subtitle = "Chương 2", Element = ElementType.Moc,
            Areas = new[] { "DongCo", "BiaRung", "RungGia", "ReCo", "DenMoc", "LongCay" },
            BossFlag = "boss_vien", CoreFlag = "core_moc", RestoredFlag = "moc_restored", EndDialog = "mien_moc_end",
            CoreLeft = "Lõi Mộc vẫn còn ở phía sau", EndText = "Lõi Mộc đã trở về. Khu rừng nhớ lại bốn mùa của nó.",
        };

        public static readonly Realm Tho = new Realm
        {
            Id = "tho", Chapter = 3, Title = "Dãy Núi Vạn Động", Subtitle = "Chương 3", Element = ElementType.Tho,
            Areas = new[] { "HemNui", "SaMac", "MoQuang", "DenTho", "LongNui" },
            BossFlag = "boss_ret", CoreFlag = "core_tho", RestoredFlag = "tho_restored", EndDialog = "thach_tho_end",
            CoreLeft = "Lõi Thổ vẫn còn ở phía sau", EndText = "Lõi Thổ đã trở về. Ngọn núi thôi run, và đứng thẳng lại.",
        };

        public static readonly Realm Thuy = new Realm
        {
            Id = "thuy", Chapter = 4, Title = "Dòng Sông Quên Biển", Subtitle = "Chương 4", Element = ElementType.Thuy,
            Areas = new[] { "BoSuoi", "ThacNuoc", "DaySau", "DenThuy", "ThanhPhoChim" },
            BossFlag = "boss_megalo", CoreFlag = "core_thuy", RestoredFlag = "thuy_restored", EndDialog = "luu_thuy_end",
            CoreLeft = "Lõi Thủy vẫn còn ở phía sau", EndText = "Lõi Thủy đã trở về. Dòng sông nhớ ra đường ra biển.",
        };

        public static readonly Realm Hoa = new Realm
        {
            Id = "hoa", Chapter = 5, Title = "Ngọn Núi Giữ Lửa", Subtitle = "Chương 5", Element = ElementType.Hoa,
            Areas = new[] { "RungChay", "DongTro", "SuonLua", "DenHoa", "MiengLua" },
            BossFlag = "boss_phuong", CoreFlag = "core_hoa", RestoredFlag = "hoa_restored", EndDialog = "nhat_hoa_end",
            CoreLeft = "Lõi Hỏa vẫn còn ở phía sau", EndText = "Lõi Hỏa đã trở về. Ngọn lửa cũ học lại cách sưởi ấm.",
        };

        /// <summary>Tâm Địa Cầu: không phải cánh hoa thứ sáu, nên không tính vào <see cref="Petals"/>.</summary>
        public static readonly Realm Loi = new Realm
        {
            Id = "loi", Chapter = 6, Title = "Tâm Địa Cầu", Subtitle = "Chương cuối", Element = ElementType.None,
            Areas = new[] { "HanhLang", "TamLoi" },
            BossFlag = "boss_honmang", CoreFlag = "core_loi", RestoredFlag = "loi_restored", EndDialog = "lep_loi_end",
            CoreLeft = "Lõi Địa Cầu vẫn còn ở phía sau", EndText = "Năm cánh hoa đã nở cùng lúc. Trái Đất thở lại.",
        };

        public static readonly Realm[] All = { Kim, Moc, Tho, Thuy, Hoa, Loi };

        /// <summary>Vùng chứa khu; khu lạ thì coi như vùng đầu.</summary>
        public static Realm Of(string area)
        {
            foreach (Realm r in All) if (Array.IndexOf(r.Areas, area) >= 0) return r;
            return Kim;
        }

        /// <summary>Chương của một điểm thử: khu của chương nào thì vào chương đó, riêng thung lũng thì theo số vùng đã hồi sinh.</summary>
        public static int ChapterOf(string area, string flags)
        {
            if (area != "DatHoang") return Of(area).Chapter;
            int n = 1;
            foreach (Realm r in All) if (Array.IndexOf(flags.Split('|'), r.RestoredFlag) >= 0) n = r.Chapter;
            return n;
        }

        /// <summary>Cờ làm một khu nở hoa trở lại: cả vùng theo Lõi, riêng đền thử thách đợi người vượt qua nó.</summary>
        public static string LookFlag(string area) => area.StartsWith("Den") ? "dew_" + Of(area).Id : Of(area).RestoredFlag;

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

        public static Realm Of(ElementType e) { foreach (Realm r in All) if (r.Element == e) return r; return null; }

        /// <summary>Số cánh hoa đã sáng lại (0..5).</summary>
        public static int Petals
        {
            get { int n = 0; foreach (Realm r in All) if (r.Element != ElementType.None && WorldState.Has(r.RestoredFlag)) n++; return n; }
        }
    }
}
