using System.Collections.Generic;
using System.IO;
using SON.EditorTools.Enemies;
using SON.EditorTools.VFX;
using SON.EditorTools.World;
using SON.Progression;
using UnityEditor;
using UnityEngine;

namespace SON.EditorTools.Chapter
{
    /// <summary>
    /// Bảng nguyên liệu của cả game: tên, nhóm, tìm ở đâu. Hình lấy từ <c>Tools/son-sprites/actors/item.mjs</c> (icon_&lt;id&gt;).
    /// Chương 1 đã có chỗ kiếm; các vùng sau mới có tên để bảng nâng cấp đủ bảy bậc.
    /// </summary>
    public static class ItemTable
    {
        public const string Dir = "Assets/_Project/Data/Resources/Items";
        const string HeartPath = "Assets/_Project/Data/Resources/Resource_TimGoblinThep.asset";

        static readonly (string id, string name, ResourceKind kind, string source)[] Rows =
        {
            // chương 1: Đất Hoang và vùng Kim
            ("nanh_than", "Nanh Than", ResourceKind.Monster, "Sói Than"),
            ("sung_da", "Sừng Đá", ResourceKind.Monster, "Bọ Hung Đá"),
            ("da_reu", "Da Rêu", ResourceKind.Monster, "Cóc Rêu"),
            ("tui_bao_tu", "Túi Bào Tử", ResourceKind.Monster, "Nấm Phun"),
            ("mang_den", "Màng Đèn", ResourceKind.Monster, "Dơi Đèn"),
            ("vo_pha_le", "Vỏ Pha Lê", ResourceKind.Monster, "Ốc Pha Lê"),
            ("gac_re", "Gạc Rễ", ResourceKind.Trophy, "Hươu Rễ, Ngoại Ô"),
            ("cang_lo", "Càng Lò", ResourceKind.Trophy, "Cua Lò, Xưởng Giả Kim"),
            ("long_muc", "Lông Mực", ResourceKind.Trophy, "Cú Thư Viện"),
            ("manh_giap_rong", "Mảnh Giáp Rỗng", ResourceKind.Trophy, "Hiệp Sĩ Rỗng, Kho Vũ Khí"),
            ("vay_ngoc", "Vảy Ngọc", ResourceKind.Trophy, "Mãng Xà Ngọc, Đại Tàn Tích"),
            ("co_tro", "Cỏ Tro", ResourceKind.Plant, "Lòng Than, Đất Hoang"),
            ("hoa_gi", "Hoa Gỉ", ResourceKind.Plant, "Ngoại Ô, Xưởng Giả Kim"),
            ("dia_y_bac", "Địa Y Bạc", ResourceKind.Plant, "Thư Viện, Kho Vũ Khí, Đại Tàn Tích"),
            ("da_den", "Đá Đền", ResourceKind.Stone, "Mọi khu của chương 1"),
            ("dong_thau", "Đồng Thau", ResourceKind.Metal, "Ngoại Ô, Xưởng Giả Kim"),
            ("thep_co", "Thép Cổ", ResourceKind.Metal, "Kho Vũ Khí, Đại Tàn Tích"),
            ("ca_mu_cong", "Cá Mù Cống", ResourceKind.Aquatic, "Hồ độc dưới cống Ngoại Ô"),
            ("tom_kinh", "Tôm Kính", ResourceKind.Aquatic, "Hồ độc ở Đại Tàn Tích"),
            ("da_mem", "Da Mềm", ResourceKind.Hide, "Thỏ Tro"),
            ("long_vu", "Lông Vũ", ResourceKind.Hide, "Cò Gỉ"),
            // vùng Mộc
            ("gai_go", "Gai Gỗ", ResourceKind.Monster, "Nhím Gai"),
            ("kim_ong", "Kim Ong", ResourceKind.Monster, "Ong Kén"),
            ("to_re", "Tơ Rễ", ResourceKind.Monster, "Nhện Rễ"),
            ("canh_hoa_nuot", "Cánh Hoa Nuốt", ResourceKind.Monster, "Hoa Nuốt"),
            ("nga_re", "Ngà Rễ", ResourceKind.Trophy, "Heo Rừng Rễ, Đồng Cỏ Lớn"),
            ("hai_la", "Hái Lá", ResourceKind.Trophy, "Bọ Ngựa Lá, Rừng Già"),
            ("phan_nguyet", "Phấn Nguyệt", ResourceKind.Trophy, "Bướm Nguyệt, Rễ Cổ Thụ"),
            ("tim_vien", "Tim Cự Viên", ResourceKind.Trophy, "Cự Viên Cổ Thụ, Lòng Cây"),
            ("lan_dem", "Lan Đêm", ResourceKind.Plant, "Rừng Già, Rễ Cổ Thụ"),
            ("duong_xi_bac", "Dương Xỉ Bạc", ResourceKind.Plant, "Đồng Cỏ Lớn, Bìa Rừng"),
            ("nhua_hoa_thach", "Nhựa Hóa Thạch", ResourceKind.Stone, "Bìa Rừng, Rừng Già, Rễ Cổ Thụ"),
            ("sat_re", "Sắt Rễ", ResourceKind.Metal, "Mọi khu của vùng Mộc"),
            ("ca_la", "Cá Lá", ResourceKind.Aquatic, "Đầm lầy ở Bìa Rừng và Rừng Già"),
            // vùng Thổ
            ("xuong_rong_hoa", "Xương Rồng Hoa", ResourceKind.Plant, "Vùng Thổ"),
            ("co_cat", "Cỏ Cát", ResourceKind.Plant, "Vùng Thổ"),
            ("ho_phach", "Hổ Phách", ResourceKind.Stone, "Vùng Thổ"),
            ("quang_sau", "Quặng Sâu", ResourceKind.Metal, "Vùng Thổ"),
            ("ca_hang_trang", "Cá Hang Trắng", ResourceKind.Aquatic, "Vùng Thổ"),
            // vùng Thủy
            ("sen_mua", "Sen Mưa", ResourceKind.Plant, "Vùng Thủy"),
            ("rong_sang", "Rong Sáng", ResourceKind.Plant, "Vùng Thủy"),
            ("ngoc_bien_sau", "Ngọc Biển Sâu", ResourceKind.Stone, "Vùng Thủy"),
            ("san_ho_thep", "San Hô Thép", ResourceKind.Metal, "Vùng Thủy"),
            ("sua_kinh", "Sứa Kính", ResourceKind.Aquatic, "Vùng Thủy"),
            // vùng Hỏa
            ("hoa_tan_lua", "Hoa Tàn Lửa", ResourceKind.Plant, "Vùng Hỏa"),
            ("reu_than", "Rêu Than", ResourceKind.Plant, "Vùng Hỏa"),
            ("than_loi_do", "Than Lõi Đỏ", ResourceKind.Metal, "Vùng Hỏa"),
            ("thuy_tinh_dung_nham", "Thủy Tinh Dung Nham", ResourceKind.Stone, "Vùng Hỏa"),
            ("ca_dung_nham", "Cá Dung Nham", ResourceKind.Aquatic, "Vùng Hỏa"),
            // Tâm Địa Cầu
            ("loi_dia_cau", "Lõi Địa Cầu", ResourceKind.Trophy, "Tâm Địa Cầu"),
            ("bui_sao_dat", "Bụi Sao Đất", ResourceKind.Plant, "Tâm Địa Cầu"),
            ("thep_nguyen_sinh", "Thép Nguyên Sinh", ResourceKind.Metal, "Tâm Địa Cầu"),
        };

        static readonly Color[] KindColors =
        { new Color(1f, 0.62f, 0.5f), new Color(1f, 0.75f, 0.35f), new Color(0.66f, 0.92f, 0.5f), new Color(0.82f, 0.78f, 0.9f), new Color(0.75f, 0.86f, 1f), new Color(0.5f, 0.88f, 1f), new Color(0.95f, 0.82f, 0.68f) };

        /// <summary>Quái nào rơi món gì.</summary>
        public static string DropOf(string enemy) => enemy switch
        {
            "soi" => "nanh_than", "bo" => "sung_da", "coc" => "da_reu", "nam" => "tui_bao_tu", "doi" => "mang_den", "oc" => "vo_pha_le",
            "huou" => "gac_re", "cua" => "cang_lo", "cu" => "long_muc", "kiemsi" => "manh_giap_rong", "ran" => "vay_ngoc",
            "nhim" => "gai_go", "ong" => "kim_ong", "nhen" => "to_re", "hoa" => "canh_hoa_nuot", "heo" => "nga_re", "bongua" => "hai_la", "buom" => "phan_nguyet",
            _ => null,
        };

        public static ResourceSO Get(string id)
        {
            string path = id == "goblin_heart" ? HeartPath : id == "kim_ore" ? "Assets/_Project/Data/Resources/Resource_QuangBacRen.asset" : $"{Dir}/Item_{id}.asset";
            var r = AssetDatabase.LoadAssetAtPath<ResourceSO>(path);
            if (r == null) throw new System.InvalidOperationException($"Chưa có nguyên liệu '{id}'");
            return r;
        }

        public static ResourceSO[] EnsureAll()
        {
            WorldManifestImporter.EnsureFolder(Dir);
            var all = new List<ResourceSO>();
            ResourceSO ore = EnemyContentBuilder.EnsureKimOre();
            ore.displayName = "Quặng Bạc"; ore.source = "Ngoại Ô, Xưởng, Thư Viện, Kho Vũ Khí, Đại Tàn Tích";
            all.Add(Finish(ore, ResourceKind.Metal));
            var heart = AssetDatabase.LoadAssetAtPath<ResourceSO>(HeartPath);
            if (heart == null) { heart = ScriptableObject.CreateInstance<ResourceSO>(); AssetDatabase.CreateAsset(heart, HeartPath); }
            heart.id = "goblin_heart"; heart.displayName = "Tim Goblin Thép"; heart.source = "Goblin Thép, Lò Phản Ứng";
            all.Add(Finish(heart, ResourceKind.Trophy));
            foreach (var row in Rows)
            {
                string path = $"{Dir}/Item_{row.id}.asset";
                var r = AssetDatabase.LoadAssetAtPath<ResourceSO>(path);
                if (r == null) { r = ScriptableObject.CreateInstance<ResourceSO>(); AssetDatabase.CreateAsset(r, path); }
                r.id = row.id; r.displayName = row.name; r.source = row.source;
                all.Add(Finish(r, row.kind));
            }
            return all.ToArray();
        }

        static ResourceSO Finish(ResourceSO r, ResourceKind kind)
        {
            r.kind = kind;
            r.color = r.idleTint = KindColors[(int)kind];
            r.icon = SpriteSheets.Clip("item_icon_" + r.id).frames[0];
            r.idle = PixelfxImporter.LoadClip("ore_kim");
            r.collect = PixelfxImporter.LoadClip("collect");
            EditorUtility.SetDirty(r);
            return r;
        }
    }
}
