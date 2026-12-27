using System.Collections.Generic;
using System.Linq;
using SON.Core;
using SON.Enemies;
using UnityEngine;

namespace SON.EditorTools.Chapter
{
    /// <summary>
    /// Bầy quái của các vùng sau vùng Kim. Mỗi loài khai một dòng: vùng, hệ, có bay không, câu báo nếu là mini boss, và số liệu.
    /// Hình lấy từ <c>Tools/son-art/beasts/&lt;vùng&gt;.mjs</c>, tên <c>&lt;vùng&gt;_&lt;loài&gt;_&lt;động tác&gt;</c>.
    /// </summary>
    public static partial class ChapterContentBuilder
    {
        sealed class Beast
        {
            public string Realm = "kim", Title;
            public bool Fly;
            public float Bar;                       // nâng thanh máu cho loài có sừng, cánh cao hơn thân
            public System.Action<EnemyDefinitionSO> Fill;
            public bool Mini => Title != null;
        }

        struct RealmLook { public ElementType element; public string slash, shot, hit, shatter; }
        static readonly Dictionary<string, RealmLook> s_looks = new Dictionary<string, RealmLook>
        {
            ["kim"] = new RealmLook { element = ElementType.Kim, slash = "kim_slash", shot = "fx_bolt", shatter = "shatter_kim" },
            ["moc"] = new RealmLook { element = ElementType.Moc, slash = "moc_whip", shot = "fx_thorn", hit = "hit_moc", shatter = "shatter_moc" },
        };

        static void Body(EnemyDefinitionSO d, string n, float armor, float hp, float w, float h) { d.displayName = n; d.maxArmor = armor; d.maxHp = hp; d.size = new Vector2(w, h); }
        static void Move(EnemyDefinitionSO d, float run, float walk, float see, float hear) { d.moveSpeed = run; d.patrolSpeed = walk; d.aggroRange = see; d.hearRange = hear; }
        static void Mini(EnemyDefinitionSO d) { d.aggroHeight = 16f; d.contactDamage = 10f; d.flinchTime = 0f; d.loseTime = 6f; d.searchTime = 7f; d.callRange = 16f; d.jumpGap = 7f; }

        static readonly Dictionary<string, Beast> s_beasts = new Dictionary<string, Beast>
        {
            // ---------- vùng Mộc ----------
            ["nhim"] = new Beast { Realm = "moc", Fill = d => // cuộn tròn lăn tới, dừng lại thì xù gai
            {
                Body(d, "Nhím Gai", 30f, 64f, 2.4f, 1.9f); Move(d, 4f, 1.6f, 14f, 6f);
                d.attackCooldown = 1.1f; d.jumpGap = 6f; d.contactDamage = 7f;
                d.attacks = new[] { Roll("Lăn Gai", 0.55f, 14f, 12f, 12f, 2.6f, 2.2f, 0.65f), Swipe("Xù Gai", 0.45f, 11f, 3.4f, 3f, 1.6f) };
            } },
            ["ong"] = new Beast { Realm = "moc", Fly = true, Fill = d => // bay theo tổ, con thấy trước gọi cả bầy
            {
                Body(d, "Ong Kén", 10f, 42f, 1.8f, 1.9f); Move(d, 6f, 2.6f, 18f, 9f);
                d.flying = true; d.hoverHeight = 5.5f; d.aggroHeight = 13f; d.attackCooldown = 1.1f; d.callRange = 18f;
                d.attacks = new[] { Lunge("Chích", 0.5f, 12f, 11f, 9f, 2f, 1.9f), Shoot("Phóng Kim", 0.6f, 8f, 16f, 14f, 1, 0f, new Vector2(0.7f, 0.6f)) };
            } },
            ["nhen"] = new Beast { Realm = "moc", Fill = d => // nhảy vồ từ xa rồi lùi lại
            {
                Body(d, "Nhện Rễ", 24f, 70f, 3f, 1.9f); Move(d, 5.6f, 2f, 16f, 8f);
                d.jumpHeight = 6f; d.jumpGap = 9f; d.attackCooldown = 1f;
                d.attacks = new[] { Slam("Vồ Mồi", 0.5f, 14f, 12f, 3.4f, 2.2f, 5f), Swipe("Đâm Rễ", 0.4f, 11f, 3.2f, 2.4f, 1.8f) };
            } },
            ["hoa"] = new Beast { Realm = "moc", Fill = d => // gần như đứng yên, phun gai hình quạt, tới gần thì ngoạm
            {
                Body(d, "Hoa Nuốt", 20f, 74f, 2.2f, 3.2f); Move(d, 1.2f, 0.6f, 19f, 6f);
                d.aggroHeight = 12f; d.attackCooldown = 1.4f; d.jumpGap = 0f; d.jumpHeight = 0f;
                d.attacks = new[] { Swipe("Ngoạm", 0.45f, 15f, 3.8f, 3.6f, 2f), Shoot("Phun Gai", 0.6f, 9f, 18f, 12f, 3, 15f, new Vector2(0.9f, 2.4f)) };
            } },
            ["heo"] = new Beast { Realm = "moc", Title = "Heo Rừng Rễ cày tung đồng cỏ", Fill = d =>
            {
                Body(d, "Heo Rừng Rễ", 140f, 340f, 5.4f, 4.2f); Move(d, 6.6f, 2f, 26f, 10f); Mini(d);
                d.attackCooldown = 0.7f; d.jumpHeight = 0f;
                d.attacks = new[] { Roll("Húc Cày Đất", 0.6f, 20f, 18f, 17f, 5.6f, 3.6f, 0.6f), Swipe("Hất Ngà", 0.45f, 17f, 5f, 5f, 3f, 0.6f), Slam("Giậm Rễ", 0.65f, 18f, 13f, 5.6f, 3f, 4f) };
            } },
            ["bongua"] = new Beast { Realm = "moc", Title = "Bọ Ngựa Lá rời khỏi tán cây", Bar = 1.6f, Fill = d =>
            {
                Body(d, "Bọ Ngựa Lá", 100f, 360f, 3.8f, 5.4f); Move(d, 6.8f, 2f, 26f, 11f); Mini(d);
                d.attackCooldown = 0.6f; d.jumpGap = 10f;
                d.attacks = new[] { Swipe("Song Liềm", 0.38f, 17f, 6f, 5.4f, 4f, 0.5f), Lunge("Chém Lướt", 0.5f, 18f, 13f, 13f, 4.4f, 4.6f), Shoot("Lưỡi Lá", 0.55f, 11f, 22f, 16f, 3, 11f, new Vector2(1.6f, 3.6f)) };
            } },
            ["buom"] = new Beast { Realm = "moc", Fly = true, Title = "Bướm Nguyệt xòe đôi cánh", Bar = 1.4f, Fill = d =>
            {
                Body(d, "Bướm Nguyệt", 70f, 330f, 3.6f, 4f); Move(d, 6.6f, 2.6f, 28f, 12f); Mini(d);
                d.flying = true; d.hoverHeight = 7f; d.attackCooldown = 0.75f;
                d.attacks = new[] { Shoot("Phấn Nguyệt", 0.6f, 10f, 23f, 11f, 7, 14f, new Vector2(0.4f, 1.2f)), Lunge("Chao Cánh", 0.55f, 17f, 15f, 12f, 4.6f, 4f) };
            } },
        };

        static Beast BeastOf(string kind) => kind != null && s_beasts.TryGetValue(kind, out Beast b) ? b : null;
        static string RealmOf(string kind) => BeastOf(kind)?.Realm ?? "kim";
        static RealmLook LookOf(string kind) => s_looks[RealmOf(kind)];
        static IEnumerable<string> RegionKinds => s_beasts.Keys;

        /// <summary>Đường dẫn số liệu của một loài, theo chương của vùng nó sống.</summary>
        public static string DataPath(string kind, bool weak = false) => $"{Folder("Data", kind)}/Enemy_{kind}{(weak ? "_weak" : "")}.asset";
        static string Folder(string top, string kind)
        {
            string realm = RealmOf(kind);
            int chapter = 1 + System.Array.IndexOf(new[] { "kim", "moc", "tho", "thuy", "hoa", "loi" }, realm);
            return $"Assets/_Project/{top}/Enemies/Chapter{chapter}";
        }
    }
}
