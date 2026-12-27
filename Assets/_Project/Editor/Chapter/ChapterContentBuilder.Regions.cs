using SON.EditorTools.VFX;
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
            public string Skin;                     // quái hai màu: mượn hình và đòn của loài này
            public ElementType Second;
            public System.Action<EnemyDefinitionSO> Fill;
            public bool Mini => Title != null;
        }

        struct RealmLook { public ElementType element; public string slash, shot, hit, shatter; }
        static readonly Dictionary<string, RealmLook> s_looks = new Dictionary<string, RealmLook>
        {
            ["kim"] = new RealmLook { element = ElementType.Kim, slash = "kim_slash", shot = "fx_bolt", shatter = "shatter_kim" },
            ["moc"] = new RealmLook { element = ElementType.Moc, slash = "moc_whip", shot = "fx_thorn", hit = "hit_moc", shatter = "shatter_moc" },
            ["tho"] = new RealmLook { element = ElementType.Tho, slash = "tho_blunt", shot = "fx_thorn", hit = "hit_tho", shatter = "shatter_tho" },
            ["thuy"] = new RealmLook { element = ElementType.Thuy, slash = "thuy_slash", shot = "fx_bolt", hit = "hit_thuy", shatter = "shatter_thuy" },
            ["hoa"] = new RealmLook { element = ElementType.Hoa, slash = "hoa_slash", shot = "fx_bolt", hit = "hit_hoa", shatter = "shatter_hoa" },
            ["loi"] = new RealmLook { element = ElementType.Kim, slash = "kim_double", shot = "fx_bolt", hit = "hit_kim", shatter = "shatter_kim" },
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

            // ---------- vùng Thổ ----------
            ["bocap"] = new Beast { Realm = "tho", Fill = d => // hai càng kẹp gần, đuôi chích vòng qua đầu
            {
                Body(d, "Bọ Cạp Đá", 44f, 104f, 3.4f, 2.2f); Move(d, 4.6f, 1.6f, 15f, 8f);
                d.attackCooldown = 0.9f; d.jumpGap = 6f; d.contactDamage = 9f;
                d.attacks = new[] { Swipe("Kẹp Càng", 0.4f, 15f, 3.8f, 2.6f, 2.2f), Lunge("Đuôi Chích", 0.55f, 18f, 8f, 8f, 3.6f, 3.4f) };
            } },
            ["tete"] = new Beast { Realm = "tho", Fill = d => // cuộn thành quả cầu đá, lăn hết đà mới dừng
            {
                Body(d, "Tê Tê Lăn", 56f, 96f, 3.2f, 2.2f); Move(d, 4f, 1.4f, 16f, 7f);
                d.attackCooldown = 1.2f; d.jumpGap = 6f; d.contactDamage = 9f;
                d.attacks = new[] { Roll("Lăn Đá", 0.6f, 18f, 16f, 15f, 3f, 2.6f, 0.8f), Swipe("Quất Đuôi", 0.45f, 13f, 3.8f, 2.6f, 2f) };
            } },
            ["kenken"] = new Beast { Realm = "tho", Fly = true, Fill = d => // lượn rất cao rồi bổ nhào
            {
                Body(d, "Kền Kền Cát", 14f, 74f, 2.6f, 2.4f); Move(d, 6.4f, 2.6f, 22f, 10f);
                d.flying = true; d.hoverHeight = 7.5f; d.aggroHeight = 16f; d.attackCooldown = 1.2f;
                d.attacks = new[] { Lunge("Bổ Nhào", 0.55f, 17f, 14f, 12f, 2.6f, 2.4f), Shoot("Ném Đá", 0.65f, 12f, 18f, 13f, 1, 0f, new Vector2(0.2f, -0.4f)) };
            } },
            ["xuong"] = new Beast { Realm = "tho", Fill = d => // đứng im giả làm cây, tới gần thì xù gai tứ phía
            {
                Body(d, "Xương Rồng Sống", 30f, 108f, 2.2f, 3.6f); Move(d, 1.4f, 0.5f, 18f, 5f);
                d.aggroHeight = 12f; d.attackCooldown = 1.3f; d.jumpGap = 0f; d.jumpHeight = 0f;
                d.attacks = new[] { Slam("Xù Gai", 0.5f, 17f, 3.2f, 4.4f, 3.6f, 0f), Shoot("Bắn Gai", 0.6f, 12f, 18f, 13f, 5, 16f, new Vector2(0.8f, 2.4f)) };
            } },
            ["ruanui"] = new Beast { Realm = "tho", Title = "Rùa Núi thức giấc, cả sườn đồi rung lên", Bar = 1.2f, Fill = d =>
            {
                Body(d, "Rùa Núi", 220f, 460f, 6.4f, 4.8f); Move(d, 3.4f, 1.2f, 26f, 10f); Mini(d);
                d.attackCooldown = 0.8f; d.jumpHeight = 0f;
                d.attacks = new[] { Slam("Giậm Núi", 0.7f, 22f, 12f, 7f, 3.4f, 4.5f), Roll("Thu Mai Trượt", 0.7f, 22f, 20f, 18f, 6.4f, 3.6f, 0.7f), Swipe("Táp", 0.45f, 19f, 6f, 4f, 4f, 0.6f) };
            } },
            ["giun"] = new Beast { Realm = "tho", Title = "Giun Cát trồi lên khỏi cồn cát", Bar = 1.4f, Fill = d =>
            {
                Body(d, "Giun Cát", 120f, 480f, 4.6f, 5.2f); Move(d, 6.8f, 2f, 28f, 14f); Mini(d);
                d.attackCooldown = 0.7f; d.jumpGap = 9f;
                d.attacks = new[] { Lunge("Lao Nuốt", 0.6f, 22f, 15f, 14f, 5f, 4.6f), Slam("Quật Thân", 0.65f, 21f, 11f, 6f, 3.2f, 6f), Shoot("Phun Cát", 0.6f, 13f, 22f, 14f, 5, 11f, new Vector2(1.6f, 4f)) };
            } },
            ["nguoida"] = new Beast { Realm = "tho", Title = "Người Đá bước ra từ vách mỏ", Bar = 1.6f, Fill = d =>
            {
                Body(d, "Người Đá", 260f, 500f, 5f, 6.4f); Move(d, 4.2f, 1.4f, 26f, 10f); Mini(d);
                d.attackCooldown = 0.75f; d.jumpGap = 6f;
                d.attacks = new[] { Swipe("Đấm Vung", 0.5f, 23f, 7f, 6f, 4.6f, 0.65f), Slam("Nện Hai Tay", 0.75f, 26f, 13f, 6.4f, 3.4f, 6f), Shoot("Ném Quặng", 0.7f, 15f, 24f, 15f, 3, 12f, new Vector2(1.8f, 5f)) };
            } },

            // ---------- vùng Thủy ----------
            ["sam"] = new Beast { Realm = "thuy", Fill = d => // giáp rất dày, húc thấp
            {
                Body(d, "Sam Giáp", 84f, 118f, 3f, 1.8f); Move(d, 4.2f, 1.6f, 15f, 7f);
                d.attackCooldown = 1f; d.jumpGap = 6f; d.contactDamage = 10f;
                d.attacks = new[] { Lunge("Húc Mai", 0.5f, 18f, 9f, 8f, 3f, 2f), Swipe("Quất Đuôi", 0.45f, 16f, 4f, 2.6f, 2.2f) };
            } },
            ["cachuon"] = new Beast { Realm = "thuy", Fly = true, Fill = d => // lao ngang như mũi kiếm, đi theo đàn
            {
                Body(d, "Cá Chuồn Kiếm", 18f, 92f, 2.4f, 1.7f); Move(d, 7.4f, 3f, 20f, 9f);
                d.flying = true; d.hoverHeight = 4.6f; d.aggroHeight = 14f; d.attackCooldown = 1f; d.callRange = 18f;
                d.attacks = new[] { Lunge("Phóng Kiếm", 0.48f, 18f, 14f, 12f, 2.6f, 1.6f) };
            } },
            ["caugai"] = new Beast { Realm = "thuy", Fill = d => // nằm yên, bắn gai tỏa tròn
            {
                Body(d, "Cầu Gai", 40f, 124f, 2.6f, 2.4f); Move(d, 1.2f, 0.5f, 18f, 5f);
                d.aggroHeight = 14f; d.attackCooldown = 1.3f; d.jumpGap = 0f; d.jumpHeight = 0f; d.contactDamage = 14f;
                d.attacks = new[] { Shoot("Tỏa Gai", 0.6f, 14f, 18f, 12f, 7, 22f, new Vector2(0f, 1.4f)), Slam("Xù Gai", 0.45f, 18f, 2.8f, 4f, 3f, 0f) };
            } },
            ["tomtit"] = new Beast { Realm = "thuy", Fill = d => // đấm cực nhanh hai nhịp
            {
                Body(d, "Tôm Tít", 34f, 112f, 3.2f, 2.4f); Move(d, 6.2f, 2f, 16f, 8f);
                d.attackCooldown = 0.7f; d.jumpGap = 8f;
                d.attacks = new[] { Swipe("Đấm Búa", 0.3f, 17f, 3.8f, 2.6f, 2.6f, 0.35f), Lunge("Bật Tôm", 0.45f, 17f, 9f, 9f, 3f, 2.4f) };
            } },
            ["bachtuoc"] = new Beast { Realm = "thuy", Title = "Bạch Tuộc Rối buông tám sợi chỉ", Bar = 1.4f, Fill = d =>
            {
                Body(d, "Bạch Tuộc Rối", 150f, 600f, 5.6f, 5.4f); Move(d, 5f, 1.8f, 28f, 12f); Mini(d);
                d.attackCooldown = 0.65f; d.jumpGap = 8f;
                d.attacks = new[] { Swipe("Quật Xúc Tu", 0.45f, 22f, 8f, 5f, 5.4f, 0.55f), Slam("Chụp Mồi", 0.65f, 25f, 13f, 6f, 3.4f, 7f), Shoot("Phun Mực", 0.55f, 15f, 24f, 12f, 5, 13f, new Vector2(1.2f, 2.6f)) };
            } },
            ["longden"] = new Beast { Realm = "thuy", Fly = true, Title = "Cá Lồng Đèn tắt đèn trong bóng tối", Bar = 1.8f, Fill = d =>
            {
                Body(d, "Cá Lồng Đèn", 120f, 580f, 5f, 4.8f); Move(d, 6.4f, 2.4f, 30f, 12f); Mini(d);
                d.flying = true; d.hoverHeight = 5.6f; d.attackCooldown = 0.7f;
                d.attacks = new[] { Lunge("Đớp Bóng Tối", 0.6f, 25f, 15f, 13f, 5.4f, 4.6f), Shoot("Đèn Mồi", 0.6f, 15f, 24f, 10f, 5, 18f, new Vector2(2f, 3.6f)) };
            } },
            ["giaolong"] = new Beast { Realm = "thuy", Title = "Giao Long Non giữ cổng thành", Bar = 1.6f, Fill = d =>
            {
                Body(d, "Giao Long Non", 170f, 640f, 5f, 5.2f); Move(d, 7f, 2f, 30f, 12f); Mini(d);
                d.attackCooldown = 0.6f; d.jumpGap = 10f;
                d.attacks = new[] { Lunge("Lao Sóng", 0.5f, 23f, 15f, 14f, 5.4f, 4.4f), Swipe("Vuốt Ngọc", 0.4f, 21f, 6.4f, 5.4f, 4.4f, 0.5f), Shoot("Thở Nước", 0.6f, 16f, 25f, 16f, 5, 9f, new Vector2(1.8f, 3.8f)) };
            } },

            // ---------- vùng Hỏa ----------
            ["kydong"] = new Beast { Realm = "hoa", Fill = d => // bò sát đất, táp rồi trườn đi
            {
                Body(d, "Kỳ Giông Than", 46f, 142f, 3.4f, 1.9f); Move(d, 5.4f, 1.8f, 16f, 8f);
                d.attackCooldown = 0.8f; d.jumpGap = 7f; d.contactDamage = 13f;
                d.attacks = new[] { Swipe("Táp Lửa", 0.38f, 20f, 3.8f, 2.4f, 2.4f, 0.45f), Lunge("Trườn Lửa", 0.5f, 21f, 11f, 10f, 3.4f, 2.2f) };
            } },
            ["caotro"] = new Beast { Realm = "hoa", Fill = d => // nhanh nhất vùng, vồ rồi lùi
            {
                Body(d, "Cáo Tro", 26f, 128f, 2.8f, 2.4f); Move(d, 8f, 2.4f, 18f, 11f);
                d.jumpHeight = 6f; d.jumpGap = 10f; d.attackCooldown = 0.75f; d.callRange = 14f;
                d.attacks = new[] { Lunge("Vồ Tro", 0.42f, 20f, 12f, 11f, 3f, 2.4f), Swipe("Cào", 0.32f, 17f, 3.4f, 2.6f, 2.2f, 0.4f) };
            } },
            ["ngaithan"] = new Beast { Realm = "hoa", Fly = true, Fill = d => // rắc phấn cháy
            {
                Body(d, "Ngài Than", 16f, 108f, 2.2f, 2.2f); Move(d, 5.8f, 2.4f, 20f, 9f);
                d.flying = true; d.hoverHeight = 6f; d.aggroHeight = 15f; d.attackCooldown = 1.1f; d.callRange = 16f;
                d.attacks = new[] { Shoot("Phấn Cháy", 0.55f, 14f, 17f, 11f, 3, 20f, new Vector2(0.2f, 0.4f)), Lunge("Lao Lửa", 0.5f, 18f, 11f, 9f, 2.2f, 2.2f) };
            } },
            ["bophao"] = new Beast { Realm = "hoa", Fill = d => // nã pháo từ xa, tới gần thì nổ hậu tự vệ
            {
                Body(d, "Bọ Pháo", 58f, 150f, 2.8f, 2.6f); Move(d, 2.6f, 1f, 22f, 7f);
                d.aggroHeight = 13f; d.attackCooldown = 1.3f; d.jumpGap = 0f; d.jumpHeight = 0f;
                d.attacks = new[] { Shoot("Nã Pháo", 0.65f, 19f, 21f, 15f, 1, 0f, new Vector2(1.4f, 2f)), Slam("Phụt Hậu", 0.5f, 21f, 3f, 4.4f, 2.6f, 1.6f) };
            } },
            ["tegiac"] = new Beast { Realm = "hoa", Title = "Tê Giác Than húc tung đồng tro", Bar = 1.2f, Fill = d =>
            {
                Body(d, "Tê Giác Than", 260f, 740f, 6.2f, 5f); Move(d, 7.4f, 2f, 28f, 10f); Mini(d);
                d.attackCooldown = 0.65f; d.jumpHeight = 0f;
                d.attacks = new[] { Roll("Húc Rực Lửa", 0.6f, 28f, 21f, 19f, 6.4f, 4f, 0.6f), Swipe("Hất Sừng", 0.42f, 24f, 6f, 5.4f, 4f, 0.55f), Slam("Giậm Than", 0.65f, 26f, 13f, 6.4f, 3.4f, 4f) };
            } },
            ["daophu"] = new Beast { Realm = "hoa", Title = "Đao Phủ Tro kéo lê lưỡi rìu", Bar = 2f, Fill = d =>
            {
                Body(d, "Đao Phủ Tro", 200f, 760f, 4.4f, 6.8f); Move(d, 5f, 1.6f, 28f, 11f); Mini(d);
                d.attackCooldown = 0.6f; d.jumpGap = 8f;
                d.attacks = new[] { Swipe("Bổ Rìu", 0.55f, 30f, 8f, 7f, 5.4f, 0.65f), Lunge("Quét Lê", 0.5f, 26f, 12f, 12f, 6f, 4.6f), Slam("Nhảy Chém", 0.7f, 30f, 15f, 6f, 3.4f, 8f) };
            } },
            ["rongthan"] = new Beast { Realm = "hoa", Fly = true, Title = "Rồng Than xé màn khói lao xuống", Bar = 1.6f, Fill = d =>
            {
                Body(d, "Rồng Than", 170f, 700f, 5.4f, 5f); Move(d, 7.4f, 2.6f, 32f, 13f); Mini(d);
                d.flying = true; d.hoverHeight = 7f; d.attackCooldown = 0.65f;
                d.attacks = new[] { Shoot("Phun Lửa", 0.55f, 17f, 26f, 15f, 5, 9f, new Vector2(2.2f, 2.4f)), Lunge("Bổ Vuốt", 0.55f, 26f, 17f, 14f, 5.4f, 4.6f) };
            } },

            // ---------- quái hai màu, mỗi vùng một con, chờ ở phòng khóa cũ khi vùng đã hồi sinh ----------
            ["kiemsi_x"] = new Beast { Realm = "kim", Skin = "kiemsi", Second = ElementType.Thuy, Title = "Hiệp Sĩ Rỗng mang hai màu" },
            ["buom_x"] = new Beast { Realm = "moc", Skin = "buom", Second = ElementType.Hoa, Fly = true, Title = "Bướm Nguyệt mang hai màu" },
            ["nguoida_x"] = new Beast { Realm = "tho", Skin = "nguoida", Second = ElementType.Kim, Title = "Người Đá mang hai màu" },
            ["bachtuoc_x"] = new Beast { Realm = "thuy", Skin = "bachtuoc", Second = ElementType.Moc, Title = "Bạch Tuộc mang hai màu" },
            ["daophu_x"] = new Beast { Realm = "hoa", Skin = "daophu", Second = ElementType.Tho, Bar = 2f, Title = "Đao Phủ Tro mang hai màu" },

            // ---------- Tâm Địa Cầu ----------
            ["manh"] = new Beast { Realm = "loi", Fly = true, Fill = d => // mảnh vỡ của Hỗn Mang, bay thành đàn
            {
                Body(d, "Mảnh Vỡ Hỗn Mang", 40f, 150f, 2f, 2.2f); Move(d, 7f, 3f, 22f, 12f);
                d.flying = true; d.hoverHeight = 5.4f; d.aggroHeight = 16f; d.attackCooldown = 0.95f; d.callRange = 20f;
                d.attacks = new[] { Shoot("Tia Vỡ", 0.5f, 17f, 19f, 15f, 3, 14f, new Vector2(0.3f, 1f)), Lunge("Đâm Thủng", 0.48f, 21f, 13f, 11f, 2.2f, 2.2f) };
            } },
            ["vebinh"] = new Beast { Realm = "loi", Fill = d => // lính gác cuối cùng: chém, lao, không biết lùi
            {
                Body(d, "Vệ Binh Lõi", 110f, 220f, 2.8f, 4.6f); Move(d, 6.2f, 1.8f, 20f, 10f);
                d.attackCooldown = 0.65f; d.jumpGap = 9f; d.contactDamage = 12f;
                d.attacks = new[] { Swipe("Chém Lõi", 0.38f, 23f, 5f, 4.6f, 3.4f, 0.45f), Lunge("Xung Kích", 0.5f, 25f, 13f, 12f, 4f, 3.8f) };
            } },
        };

        /// <summary>Hình của loài: quái hai màu mượn của loài gốc.</summary>
        static string SkinOf(string kind) => BeastOf(kind)?.Skin ?? kind;

        /// <summary>Bacterian Đột Biến (spec §5.4): loài gốc khỏe hơn, cứ chừng tám giây đổi sang hệ thứ hai.</summary>
        static void Mutate(EnemyDefinitionSO d, ElementType second)
        {
            d.displayName += " Hai Màu";
            d.maxHp *= 4f; d.maxArmor *= 1.5f; d.attackCooldown *= 0.9f;
            d.secondElement = second; d.shiftInterval = 8f; d.shiftTime = 1f;
            d.shiftVfx = PixelfxImporter.LoadClip("react_bloom");
        }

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
