using System.Collections.Generic;
using SON.Chapter;
using SON.EditorTools.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SON.EditorTools.Chapter
{
    /// <summary>
    /// Phần hình của một khu: khối đất nhiều lớp sâu, sương và tia sáng, cây cỏ, nước, không khí, hậu kỳ.
    /// Bảng <see cref="Styles"/> là nơi chỉnh màu và mật độ của từng chủ đề; chạy lại Build All Areas để áp dụng.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // bảng hằng, chỉ dùng trong Editor
    public static class AreaArtBuilder
    {
        public const string MoodDir = "Assets/_Project/Data/Moods";
        const float T = LevelFile.Tile;

        public class Style
        {
            public string ground, alive;          // chất liệu Ground_*
            public string hall;                   // nền nội thất Hall_*, rỗng = ngoài trời
            public float rough = 0.5f, bump = 3f, gloss = 0.35f;
            public Color deep, dryA, dryB, lushA, lushB, ember = Color.black;
            public float dry = 0.35f, lush = 0.85f;
            public float grass = 0.75f, bush = 0.14f, hang = 0.3f, trees = 0f, fore = 0.5f;
            public Look barren, restored;
            public int fall = 0;                  // 0 không, 1 nước, 2 nước bẩn, 3 nóng chảy, 4 mực
            public bool puddles, dryFalls = true;
            // từ chương 2: mỗi chủ đề tự khai nền hồi sinh, tiếng nền, hạt bay, màu lối ra
            public string back1, amb;
            public bool open;                     // có trời dù khai nền nội thất cho các phòng "Trong ..."
            public Color exit;
            public MoteSpec[] motes;
        }

        public struct MoteSpec
        {
            public string name; public Color color; public float rate, size; public Vector2 drift; public bool glow;
            /// <summary>−1 chỉ khi hoang tàn, 1 chỉ khi hồi sinh, 0 luôn có.</summary>
            public int when;
            public MoteSpec(int w, string n, Color c, float r, float dx, float dy, float s, bool g) { when = w; name = n; color = c; rate = r; drift = new Vector2(dx, dy); size = s; glow = g; }
        }

        public class Look
        {
            public Color amb, sun, fog, rim, self, ray, leafA, leafB, back = Color.white;
            public Vector3 dir = new Vector3(-0.5f, 0.8f, 0.4f);
            public float mist = 0.35f, rays = 0.3f, wind = 1f, windDir = 1f, exposure, contrast = 6f, sat = 6f, vig = 0.28f, bloom = 0.7f;
        }

        static Color C(float r, float g, float b) => new Color(r, g, b);
        static Color X(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);

        /// <summary>Không khí lúc hồi sinh của nội thất: sáng, ấm, xanh hơn bản hoang tàn.</summary>
        static Look Bright(Look a, Color sun, Color fog) => new Look
        {
            amb = Color.Lerp(a.amb * 1.28f, C(0.86f, 0.92f, 0.86f), 0.35f), sun = sun, fog = fog, rim = C(0.8f, 0.8f, 0.55f), self = a.self * 0.6f, ray = C(1f, 0.97f, 0.82f), dir = a.dir,
            leafA = X(0x6fae3c), leafB = X(0xffd0e0), back = C(1.18f, 1.2f, 1.12f), mist = a.mist * 0.7f, rays = 0.42f, wind = 0.9f, exposure = 0.1f, contrast = 4f, sat = 12f, vig = 0.18f, bloom = 0.8f,
        };

        static readonly Look Spring = new Look
        {
            amb = C(0.7f, 0.82f, 0.86f), sun = C(1.22f, 1.1f, 0.82f), fog = C(0.7f, 0.87f, 0.82f), rim = C(0.92f, 0.92f, 0.6f), self = C(0.2f, 0.17f, 0.12f), ray = C(1f, 0.97f, 0.8f),
            leafA = X(0x74b53a), leafB = X(0xffb4d2), mist = 0.26f, rays = 0.34f, wind = 1.1f, exposure = 0.05f, contrast = 6f, sat = 10f, vig = 0.16f, bloom = 0.75f,
        };

        static readonly Dictionary<string, Style> Styles = Make();

        static Dictionary<string, Style> Make()
        {
            var than = new Look { amb = C(0.56f, 0.42f, 0.46f), sun = C(1.05f, 0.56f, 0.34f), fog = C(0.4f, 0.2f, 0.18f), rim = C(1f, 0.5f, 0.24f), self = C(0.62f, 0.42f, 0.28f), ray = C(1f, 0.6f, 0.35f), dir = new Vector3(0.35f, 0.8f, 0.4f), leafA = X(0xff9a40), leafB = X(0xffd890), mist = 0.42f, rays = 0.26f, wind = 0.35f, sat = 8f, vig = 0.34f, bloom = 1.0f };
            var hoang = new Look { amb = C(0.64f, 0.56f, 0.72f), sun = C(1.12f, 0.7f, 0.5f), fog = C(0.66f, 0.42f, 0.5f), rim = C(1f, 0.56f, 0.4f), self = C(0.72f, 0.56f, 0.46f), ray = C(1f, 0.72f, 0.52f), dir = new Vector3(0.72f, 0.5f, 0.42f), leafA = X(0xa98468), leafB = X(0x6b5560), mist = 0.42f, rays = 0.24f, wind = 1.25f, windDir = -1f, sat = 8f, vig = 0.3f, bloom = 0.75f };
            var pho = new Look { amb = C(0.54f, 0.64f, 0.64f), sun = C(1.05f, 0.86f, 0.58f), fog = C(0.5f, 0.52f, 0.42f), rim = C(0.95f, 0.8f, 0.5f), self = C(0.5f, 0.38f, 0.28f), ray = C(1f, 0.88f, 0.6f), leafA = X(0x8c8a48), leafB = X(0xb27c44), mist = 0.42f, rays = 0.32f, wind = 0.9f, windDir = -1f, vig = 0.3f, bloom = 0.75f };
            var xuong = new Look { amb = C(0.62f, 0.52f, 0.48f), sun = C(1.08f, 0.78f, 0.48f), fog = C(0.5f, 0.34f, 0.22f), rim = C(1f, 0.68f, 0.36f), self = C(0.52f, 0.38f, 0.26f), ray = C(1f, 0.8f, 0.5f), leafA = X(0xffb060), leafB = X(0x8a6a48), mist = 0.42f, rays = 0.34f, wind = 0.4f, vig = 0.32f, bloom = 0.85f };
            var thu = new Look { amb = C(0.62f, 0.57f, 0.8f), sun = C(0.96f, 0.86f, 1.08f), fog = C(0.5f, 0.45f, 0.7f), rim = C(0.86f, 0.76f, 1f), self = C(0.5f, 0.38f, 0.32f), ray = C(0.95f, 0.9f, 1f), leafA = X(0xe8dcc8), leafB = X(0xb8a4d8), mist = 0.4f, rays = 0.4f, wind = 0.35f, vig = 0.3f, bloom = 0.85f };
            var kho = new Look { amb = C(0.64f, 0.5f, 0.53f), sun = C(1.1f, 0.68f, 0.55f), fog = C(0.48f, 0.26f, 0.26f), rim = C(1f, 0.55f, 0.42f), self = C(0.54f, 0.38f, 0.3f), ray = C(1f, 0.72f, 0.6f), leafA = X(0xd07050), leafB = X(0x6c4844), mist = 0.4f, rays = 0.34f, wind = 0.4f, vig = 0.32f, bloom = 0.85f };
            var dai = new Look { amb = C(0.5f, 0.68f, 0.68f), sun = C(0.92f, 1.08f, 0.88f), fog = C(0.34f, 0.56f, 0.5f), rim = C(0.75f, 1f, 0.8f), self = C(0.48f, 0.4f, 0.3f), ray = C(0.88f, 1f, 0.85f), leafA = X(0x5fa060), leafB = X(0xb8d890), mist = 0.46f, rays = 0.42f, wind = 0.7f, vig = 0.28f, bloom = 0.85f };
            var dong = new Look { amb = C(0.62f, 0.62f, 0.52f), sun = C(1.12f, 0.92f, 0.56f), fog = C(0.68f, 0.6f, 0.4f), rim = C(1f, 0.86f, 0.46f), self = C(0.46f, 0.4f, 0.28f), ray = C(1f, 0.92f, 0.62f), dir = new Vector3(0.6f, 0.62f, 0.42f), leafA = X(0xb89a48), leafB = X(0xd8c878), mist = 0.36f, rays = 0.32f, wind = 1.5f, windDir = -1f, sat = 6f, vig = 0.24f, bloom = 0.75f };
            var rung = new Look { amb = C(0.42f, 0.56f, 0.56f), sun = C(0.92f, 0.96f, 0.66f), fog = C(0.28f, 0.42f, 0.38f), rim = C(0.72f, 0.95f, 0.6f), self = C(0.42f, 0.42f, 0.3f), ray = C(0.9f, 1f, 0.7f), leafA = X(0x6c8c40), leafB = X(0xa8763c), mist = 0.48f, rays = 0.46f, wind = 0.7f, vig = 0.32f, bloom = 0.85f };
            var re = new Look { amb = C(0.48f, 0.5f, 0.46f), sun = C(1f, 0.88f, 0.6f), fog = C(0.34f, 0.32f, 0.22f), rim = C(0.86f, 0.95f, 0.55f), self = C(0.5f, 0.42f, 0.28f), ray = C(1f, 0.95f, 0.66f), leafA = X(0x86a84c), leafB = X(0xe0b860), mist = 0.44f, rays = 0.36f, wind = 0.35f, vig = 0.32f, bloom = 0.9f };
            // vùng Thổ: nắng vàng gắt ngoài hẻm, hổ phách trong mỏ tối
            var hem = new Look { amb = C(0.68f, 0.56f, 0.5f), sun = C(1.2f, 0.88f, 0.52f), fog = C(0.78f, 0.56f, 0.36f), rim = C(1f, 0.78f, 0.42f), self = C(0.5f, 0.38f, 0.26f), ray = C(1f, 0.86f, 0.56f), dir = new Vector3(0.55f, 0.7f, 0.42f), leafA = X(0xa8803c), leafB = X(0xd8b468), mist = 0.4f, rays = 0.3f, wind = 1.7f, windDir = -1f, sat = 7f, vig = 0.24f, bloom = 0.75f };
            var mo = new Look { amb = C(0.42f, 0.4f, 0.52f), sun = C(1.05f, 0.8f, 0.48f), fog = C(0.3f, 0.24f, 0.28f), rim = C(1f, 0.76f, 0.36f), self = C(0.52f, 0.38f, 0.24f), ray = C(1f, 0.82f, 0.48f), leafA = X(0x8c7a40), leafB = X(0x7a62a8), mist = 0.42f, rays = 0.34f, wind = 0.3f, vig = 0.36f, bloom = 1f };
            // vùng Thủy: mưa xám xanh ngoài suối, xanh thẳm dưới đáy
            var suoi = new Look { amb = C(0.52f, 0.62f, 0.72f), sun = C(0.88f, 0.96f, 1.04f), fog = C(0.46f, 0.58f, 0.68f), rim = C(0.7f, 0.92f, 1f), self = C(0.4f, 0.4f, 0.36f), ray = C(0.86f, 0.96f, 1f), dir = new Vector3(-0.4f, 0.8f, 0.42f), leafA = X(0x4c7c64), leafB = X(0x7cb4a0), mist = 0.52f, rays = 0.28f, wind = 1.3f, windDir = -1f, sat = 6f, vig = 0.28f, bloom = 0.8f };
            var chim = new Look { amb = C(0.34f, 0.52f, 0.66f), sun = C(0.7f, 0.98f, 1.1f), fog = C(0.14f, 0.32f, 0.46f), rim = C(0.5f, 0.95f, 1f), self = C(0.36f, 0.42f, 0.44f), ray = C(0.6f, 0.95f, 1f), leafA = X(0x2c8c84), leafB = X(0xe07890), mist = 0.5f, rays = 0.46f, wind = 0.9f, sat = 8f, vig = 0.36f, bloom = 1f };
            // vùng Hỏa: khói tro mù mịt, miệng núi rực đỏ
            var tro = new Look { amb = C(0.5f, 0.42f, 0.46f), sun = C(1.16f, 0.62f, 0.36f), fog = C(0.44f, 0.28f, 0.26f), rim = C(1f, 0.52f, 0.24f), self = C(0.5f, 0.36f, 0.28f), ray = C(1f, 0.64f, 0.36f), dir = new Vector3(0.5f, 0.68f, 0.42f), leafA = X(0x6c4c40), leafB = X(0xe07030), mist = 0.54f, rays = 0.3f, wind = 1.2f, windDir = -1f, sat = 8f, vig = 0.34f, bloom = 0.95f };
            var lua = new Look { amb = C(0.52f, 0.36f, 0.4f), sun = C(1.2f, 0.58f, 0.3f), fog = C(0.42f, 0.16f, 0.12f), rim = C(1f, 0.5f, 0.2f), self = C(0.58f, 0.36f, 0.24f), ray = C(1f, 0.6f, 0.3f), leafA = X(0xe07028), leafB = X(0xffc060), mist = 0.46f, rays = 0.36f, wind = 0.5f, sat = 10f, vig = 0.34f, bloom = 1.05f };
            // Tâm Địa Cầu: tím than, mạch sáng đủ năm màu
            var tam = new Look { amb = C(0.46f, 0.42f, 0.64f), sun = C(1f, 0.84f, 0.9f), fog = C(0.26f, 0.18f, 0.38f), rim = C(0.95f, 0.72f, 1f), self = C(0.48f, 0.38f, 0.42f), ray = C(1f, 0.84f, 0.95f), leafA = X(0x8c68c8), leafB = X(0xf0b4d8), mist = 0.44f, rays = 0.42f, wind = 0.4f, sat = 9f, vig = 0.34f, bloom = 1.05f };
            Color lA = X(0x23602c), lB = X(0xa4d04c);
            return new Dictionary<string, Style>
            {
                ["Than"] = new Style { ground = "Than", hall = "Than", deep = X(0x160c14), dryA = X(0x2c161a), dryB = X(0x7a4236), dry = 0.22f, lushA = X(0x2c161a), lushB = X(0x7a4236), lush = 0.22f, ember = new Color(1.5f, 0.42f, 0.08f), rough = 0.7f, grass = 0.34f, bush = 0.04f, hang = 0.4f, fore = 0.7f, barren = than, restored = than, fall = 3 },
                ["HoangMac"] = new Style { ground = "HoangMac", alive = "HoangMac_R", deep = X(0x1c1424), dryA = X(0x4a3a44), dryB = X(0xb4967a), dry = 0.3f, lushA = lA, lushB = lB, lush = 0.95f, rough = 0.62f, grass = 0.85f, bush = 0.16f, hang = 0.35f, trees = 0.36f, fore = 0.6f, barren = hoang, restored = Spring, fall = 1, puddles = true, dryFalls = false },
                ["NgoaiO"] = new Style { ground = "NgoaiO", hall = "Hall_Cong", deep = X(0x10181a), dryA = X(0x34462a), dryB = X(0x96984c), dry = 0.5f, lushA = lA, lushB = lB, rough = 0.42f, gloss = 0.5f, grass = 0.7f, bush = 0.16f, hang = 0.4f, trees = 0.35f, fore = 0.6f, barren = pho, restored = Spring, fall = 2, puddles = true },
                ["Xuong"] = new Style { ground = "Xuong", hall = "Hall_Xuong", deep = X(0x181014), dryA = X(0x44342a), dryB = X(0x9a7448), dry = 0.24f, lushA = lA, lushB = lB, rough = 0.34f, gloss = 0.75f, grass = 0.34f, bush = 0.06f, hang = 0.36f, fore = 0.7f, barren = xuong, restored = Bright(xuong, C(1.2f, 1.05f, 0.76f), C(0.74f, 0.66f, 0.46f)), fall = 3 },
                ["ThuVien"] = new Style { ground = "ThuVien", hall = "Hall_ThuVien", deep = X(0x140f24), dryA = X(0x3a3258), dryB = X(0x8a7ca8), dry = 0.24f, lushA = X(0x305c6c), lushB = X(0xa8d49a), rough = 0.28f, gloss = 0.6f, grass = 0.36f, bush = 0.07f, hang = 0.4f, fore = 0.7f, barren = thu, restored = Bright(thu, C(1.15f, 1.08f, 1f), C(0.72f, 0.7f, 0.86f)), fall = 4 },
                ["KhoVuKhi"] = new Style { ground = "KhoVuKhi", hall = "Hall_KhoVuKhi", deep = X(0x180c14), dryA = X(0x4a2a2c), dryB = X(0xa46c50), dry = 0.22f, lushA = lA, lushB = lB, rough = 0.34f, gloss = 0.8f, grass = 0.32f, bush = 0.05f, hang = 0.36f, fore = 0.7f, barren = kho, restored = Bright(kho, C(1.2f, 1f, 0.84f), C(0.76f, 0.58f, 0.5f)), fall = 3 },
                ["DaiTanTich"] = new Style { ground = "DaiTanTich", hall = "Hall_DaiTanTich", deep = X(0x081a1e), dryA = X(0x1c4c44), dryB = X(0x7cae74), dry = 0.7f, lushA = X(0x17604e), lushB = X(0x8ad48a), rough = 0.6f, gloss = 0.55f, grass = 0.85f, bush = 0.2f, hang = 0.6f, trees = 0.4f, fore = 0.7f, barren = dai, restored = Bright(dai, C(1.12f, 1.16f, 0.9f), C(0.6f, 0.82f, 0.7f)), fall = 1, puddles = true },
                ["DongCo"] = new Style { ground = "DongCo", alive = "DongCo_R", deep = X(0x181a14), dryA = X(0x6a6230), dryB = X(0xd8c468), dry = 0.95f, lushA = lA, lushB = lB, lush = 1f, rough = 0.62f, grass = 1f, bush = 0.2f, hang = 0.3f, trees = 0.3f, fore = 0.6f, barren = dong, restored = Spring, fall = 1, puddles = true, back1 = "MocDong_R", amb = "amb_moc", exit = new Color(0.78f, 1f, 0.6f),
                    motes = new[] { new MoteSpec(-1, "Seeds", C(1f, 0.94f, 0.7f), 22f, -1.6f, 0.35f, 0.2f, true), new MoteSpec(1, "Pollen", C(1f, 0.95f, 0.6f), 24f, 0.7f, 0.5f, 0.2f, true), new MoteSpec(1, "Petals", C(1f, 0.72f, 0.86f), 10f, 1.6f, -1f, 0.42f, false) } },
                ["Rung"] = new Style { ground = "Rung", alive = "Rung_R", hall = "Hall_ReCay", open = true, deep = X(0x0c1614), dryA = X(0x2c4c2c), dryB = X(0x8ca04c), dry = 0.9f, lushA = lA, lushB = lB, lush = 1f, rough = 0.6f, gloss = 0.45f, grass = 0.95f, bush = 0.28f, hang = 0.6f, trees = 0.55f, fore = 0.8f, barren = rung, restored = Bright(rung, C(1.16f, 1.14f, 0.78f), C(0.56f, 0.78f, 0.58f)), fall = 1, puddles = true, back1 = "MocRung_R", amb = "amb_moc", exit = new Color(0.72f, 1f, 0.66f),
                    motes = new[] { new MoteSpec(0, "Fireflies", C(0.86f, 1f, 0.45f), 16f, 0.2f, 0.3f, 0.24f, true), new MoteSpec(-1, "LeavesDry", C(0.86f, 0.6f, 0.28f), 9f, -1f, -1.1f, 0.42f, false), new MoteSpec(1, "Petals", C(1f, 0.76f, 0.88f), 9f, 1.2f, -0.9f, 0.42f, false) } },
                ["ReCay"] = new Style { ground = "ReCay", hall = "Hall_ReCay", deep = X(0x140e0c), dryA = X(0x40502a), dryB = X(0xa8a850), dry = 0.6f, lushA = lA, lushB = lB, rough = 0.55f, gloss = 0.5f, grass = 0.7f, bush = 0.12f, hang = 0.7f, fore = 0.7f, barren = re, restored = Bright(re, C(1.18f, 1.08f, 0.76f), C(0.66f, 0.72f, 0.5f)), fall = 1, amb = "amb_moc", exit = new Color(0.8f, 1f, 0.62f),
                    motes = new[] { new MoteSpec(0, "Sap", C(1f, 0.82f, 0.36f), 18f, 0.1f, 0.6f, 0.22f, true), new MoteSpec(0, "Spores", C(0.72f, 1f, 0.66f), 12f, 0.3f, 0.3f, 0.2f, true) } },
                ["HemNui"] = new Style { ground = "HemNui", alive = "HemNui_R", hall = "Hall_MoQuang", open = true, deep = X(0x20140e), dryA = X(0x7a5a2c), dryB = X(0xd8b060), dry = 0.55f, lushA = X(0x3c6a2c), lushB = X(0xc4cc58), lush = 0.95f, rough = 0.6f, grass = 0.7f, bush = 0.16f, hang = 0.3f, trees = 0.22f, fore = 0.6f, barren = hem, restored = Bright(hem, C(1.24f, 1.08f, 0.78f), C(0.78f, 0.78f, 0.6f)), fall = 1, puddles = false, dryFalls = false, back1 = "ThoHem_R", amb = "amb_tho", exit = new Color(1f, 0.84f, 0.5f),
                    motes = new[] { new MoteSpec(-1, "Sand", C(1f, 0.84f, 0.56f), 34f, -3f, 0.05f, 0.18f, false), new MoteSpec(0, "Amber", C(1f, 0.78f, 0.34f), 9f, -0.4f, 0.4f, 0.2f, true), new MoteSpec(1, "Petals", C(1f, 0.8f, 0.6f), 9f, 1.4f, -0.9f, 0.42f, false) } },
                ["MoQuang"] = new Style { ground = "MoQuang", hall = "Hall_MoQuang", deep = X(0x140f16), dryA = X(0x4a3c34), dryB = X(0xa8884c), dry = 0.3f, lushA = lA, lushB = lB, rough = 0.5f, gloss = 0.6f, grass = 0.36f, bush = 0.07f, hang = 0.42f, fore = 0.7f, barren = mo, restored = Bright(mo, C(1.18f, 1f, 0.72f), C(0.62f, 0.52f, 0.46f)), fall = 1, puddles = true, amb = "amb_cave", exit = new Color(1f, 0.8f, 0.45f),
                    motes = new[] { new MoteSpec(0, "Amber", C(1f, 0.78f, 0.34f), 16f, 0.1f, 0.35f, 0.2f, true), new MoteSpec(0, "Glint", C(0.6f, 0.8f, 1f), 9f, 0.2f, 0.2f, 0.18f, true) } },
                ["ThacNuoc"] = new Style { ground = "ThacNuoc", alive = "ThacNuoc_R", hall = "Hall_ThanhPhoChim", open = true, deep = X(0x0e1820), dryA = X(0x2c5048), dryB = X(0x7ca880), dry = 0.8f, lushA = X(0x1c6a4c), lushB = X(0xa0dc78), lush = 1f, rough = 0.44f, gloss = 0.7f, grass = 0.85f, bush = 0.2f, hang = 0.5f, trees = 0.3f, fore = 0.7f, barren = suoi, restored = Spring, fall = 1, puddles = true, back1 = "ThuyThac_R", amb = "amb_thuy", exit = new Color(0.6f, 0.9f, 1f),
                    motes = new[] { new MoteSpec(-1, "Rain", C(0.72f, 0.88f, 1f), 90f, -3f, -13f, 0.13f, false), new MoteSpec(0, "Spray", C(0.8f, 0.96f, 1f), 14f, 0.3f, 0.5f, 0.2f, true), new MoteSpec(1, "Petals", C(1f, 0.84f, 0.94f), 10f, 1.3f, -0.9f, 0.42f, false) } },
                ["ThanhPhoChim"] = new Style { ground = "ThanhPhoChim", hall = "Hall_ThanhPhoChim", deep = X(0x06141e), dryA = X(0x1c4c54), dryB = X(0x58a8a0), dry = 0.6f, lushA = X(0x14645c), lushB = X(0x90e8c0), rough = 0.4f, gloss = 0.75f, grass = 0.7f, bush = 0.16f, hang = 0.5f, fore = 0.8f, barren = chim, restored = Bright(chim, C(0.98f, 1.12f, 1.1f), C(0.4f, 0.7f, 0.8f)), fall = 1, puddles = false, amb = "amb_thuy", exit = new Color(0.5f, 0.95f, 1f),
                    motes = new[] { new MoteSpec(0, "Bubbles", C(0.7f, 0.95f, 1f), 24f, 0.1f, 1.5f, 0.2f, true), new MoteSpec(0, "Plankton", C(0.5f, 1f, 0.85f), 14f, 0.3f, 0.1f, 0.18f, true) } },
                ["TroNui"] = new Style { ground = "TroNui", alive = "TroNui_R", hall = "Hall_MiengLua", open = true, deep = X(0x140c0e), dryA = X(0x342a2c), dryB = X(0x8c6450), dry = 0.4f, lushA = X(0x3c5a2c), lushB = X(0xd8b048), lush = 0.95f, ember = new Color(0.9f, 0.26f, 0.05f), rough = 0.62f, grass = 0.55f, bush = 0.12f, hang = 0.36f, trees = 0.34f, fore = 0.7f, barren = tro, restored = Bright(tro, C(1.24f, 1.02f, 0.76f), C(0.78f, 0.64f, 0.54f)), fall = 3, puddles = false, back1 = "HoaTro_R", amb = "amb_hoa", exit = new Color(1f, 0.66f, 0.36f),
                    motes = new[] { new MoteSpec(0, "Embers", C(1f, 0.56f, 0.2f), 24f, -0.8f, 1.3f, 0.2f, true), new MoteSpec(-1, "Ash", C(0.72f, 0.64f, 0.62f), 22f, -1.4f, -0.7f, 0.22f, false), new MoteSpec(1, "Petals", C(1f, 0.74f, 0.5f), 9f, 1.3f, -0.8f, 0.42f, false) } },
                ["MiengLua"] = new Style { ground = "MiengLua", hall = "Hall_MiengLua", deep = X(0x180a0c), dryA = X(0x3c1c1a), dryB = X(0x9c5434), dry = 0.24f, lushA = lA, lushB = lB, ember = new Color(1.4f, 0.4f, 0.08f), rough = 0.5f, gloss = 0.6f, grass = 0.3f, bush = 0.05f, hang = 0.4f, fore = 0.7f, barren = lua, restored = Bright(lua, C(1.22f, 0.94f, 0.68f), C(0.7f, 0.46f, 0.36f)), fall = 3, amb = "amb_hoa", exit = new Color(1f, 0.6f, 0.3f),
                    motes = new[] { new MoteSpec(0, "Embers", C(1f, 0.6f, 0.22f), 32f, 0.2f, 1.9f, 0.2f, true) } },
                ["TamDia"] = new Style { ground = "TamDia", hall = "Hall_TamDia", deep = X(0x100a1c), dryA = X(0x3c2c5c), dryB = X(0xa484c8), dry = 0.4f, lushA = X(0x4c3c8c), lushB = X(0xf0b0dc), ember = new Color(0.6f, 0.25f, 0.7f), rough = 0.4f, gloss = 0.7f, grass = 0.45f, bush = 0.1f, hang = 0.5f, fore = 0.7f, barren = tam, restored = Bright(tam, C(1.16f, 1.04f, 1.06f), C(0.66f, 0.56f, 0.78f)), fall = 4, amb = "amb_cave", exit = new Color(1f, 0.8f, 0.95f),
                    motes = new[] { new MoteSpec(0, "Embers", C(1f, 0.7f, 0.4f), 12f, 0.1f, 1f, 0.2f, true), new MoteSpec(0, "Pollen", C(0.8f, 0.66f, 1f), 14f, 0.3f, 0.4f, 0.2f, true) } },
            };
        }

        public static Style StyleOf(string theme) => Styles.TryGetValue(theme, out Style s) ? s : throw new System.InvalidOperationException($"Chưa có phong cách cho chủ đề '{theme}'");

        // ---------- không khí ----------

        static AreaMoodSO Mood(string name, Look l)
        {
            WorldManifestImporter.EnsureFolder(MoodDir);
            string path = $"{MoodDir}/{name}.asset";
            var m = AssetDatabase.LoadAssetAtPath<AreaMoodSO>(path);
            if (m == null) { m = ScriptableObject.CreateInstance<AreaMoodSO>(); AssetDatabase.CreateAsset(m, path); }
            m.ambient = l.amb; m.sun = l.sun; m.sunDirection = l.dir; m.rim = l.rim; m.self = l.self; m.fog = l.fog; m.mist = l.mist; m.ray = l.ray; m.rays = l.rays; m.backdrop = l.back;
            m.wind = l.wind; m.windDirection = l.windDir; m.leafA = l.leafA; m.leafB = l.leafB; m.exposure = l.exposure; m.contrast = l.contrast; m.saturation = l.sat; m.vignette = l.vig; m.bloom = l.bloom;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Volume Post(Transform root)
        {
            const string path = MoodDir + "/PP_Chapter1.asset";
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (p == null) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, path); }
            V Get<V>() where V : VolumeComponent { if (p.TryGet(out V v)) return v; v = p.Add<V>(true); AssetDatabase.AddObjectToAsset(v, p); return v; }
            var b = Get<Bloom>(); b.scatter.value = 0.62f; b.intensity.value = 0.7f; b.threshold.value = 0.92f; b.highQualityFiltering.value = true; b.tint.value = Color.white;
            var g = Get<Vignette>(); g.smoothness.value = 0.55f; g.color.value = new Color(0.03f, 0.02f, 0.06f);
            Get<ColorAdjustments>();
            EditorUtility.SetDirty(p);
            var go = new GameObject("Post") { layer = 0 };
            go.transform.SetParent(root, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 10f; vol.sharedProfile = p;
            return vol;
        }

        public static AreaStage Stage(LevelFile l, Transform root, Texture2D field, Texture2D light, Style s)
        {
            var g = new GameObject("Stage");
            g.transform.SetParent(root, false);
            var st = g.AddComponent<AreaStage>();
            Material leaf = SpriteSheets.Make("Leaf", "SON/World", m => { m.SetTexture("_BaseMap", SpriteSheets.Tex(SpriteSheets.DecorDir + "/Leaf.png")); Blend(m, false); });
            ParticleSystem leaves = Particles("Leaves", g.transform, leaf, SortOrder.Player + 8, 0.35f, 0.9f, 2.2f);
            st.Configure(field, light, SpriteSheets.Tex(SpriteSheets.TileDir + "/Noise.png"), new Vector2(l.w * T, l.h * T), Mood(l.theme, s.barren), Mood(l.theme + "_R", s.restored), leaves, Post(root));
            return st;
        }

        static void Blend(Material m, bool add) { m.SetFloat("_Src", (float)BlendMode.SrcAlpha); m.SetFloat("_Dst", (float)(add ? BlendMode.One : BlendMode.OneMinusSrcAlpha)); }

        public static ParticleSystem Particles(string n, Transform p, Material mat, int order, float gravity, float turbulence, float life)
        {
            var g = new GameObject(n);
            g.transform.SetParent(p, false);
            var ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = false; main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 220; main.gravityModifier = gravity; main.startLifetime = life; main.startSpeed = 0f;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var no = ps.noise; no.enabled = turbulence > 0f; no.strength = turbulence; no.frequency = 0.5f;
            var li = ps.limitVelocityOverLifetime; li.enabled = turbulence > 0f; li.limit = 5f; li.dampen = 0.08f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = gr;
            var rol = ps.rotationOverLifetime; rol.enabled = turbulence > 0f; rol.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.sortingOrder = order; r.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        // ---------- khối đất, sương, tia sáng ----------

        static Renderer Sheet(Transform p, string n, Material m, int order)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = n;
            q.transform.SetParent(p, false);
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = m; r.sortingOrder = order; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }

        /// <summary>Tấm phẳng đặt tay (màn sáng trong cổng đá).</summary>
        public static Renderer Quad(Transform p, string n, Material m, int order) => Sheet(p, n, m, order);

        /// <summary>Một tấm luôn che kín khung hình ở độ sâu z.</summary>
        public static GameObject Cover(Transform p, string n, Material m, float z, int order)
        {
            var g = new GameObject(n);
            g.transform.SetParent(p, false);
            g.AddComponent<CameraSheets>().Configure(new[] { Sheet(g.transform, "Sheet", m, order) }, new[] { z });
            return g;
        }

        static Material Ground(string theme, string part, bool alive, Style s, float kind, float grow, float haze, float tint, float cover)
        {
            string tex = alive && s.alive != null ? s.alive : s.ground;
            return SpriteSheets.Make($"Ground_{theme}_{part}{(alive ? "_R" : "")}", "SON/Ground", m =>
            {
                m.SetTexture("_BaseMap", SpriteSheets.Tex($"{SpriteSheets.TileDir}/Ground_{tex}.png"));
                m.SetColor("_BaseColor", new Color(tint, tint, tint, 1f) * (alive ? 1.12f : 1f));
                m.SetFloat("_Kind", kind); m.SetFloat("_Grow", grow); m.SetFloat("_Haze", haze);
                m.SetFloat("_Rough", s.rough * (kind > 0.5f ? 1.5f : 1f)); m.SetFloat("_Bump", s.bump); m.SetFloat("_Gloss", s.gloss);
                m.SetColor("_Deep", kind > 1.5f ? s.deep * 0.45f : s.deep); m.SetFloat("_Fall", kind > 1.5f ? 1.6f : 0.42f);
                m.SetColor("_CoverA", alive ? s.lushA : s.dryA); m.SetColor("_CoverB", alive ? s.lushB : s.dryB);
                m.SetFloat("_Cover", cover * (alive ? s.lush : s.dry)); m.SetColor("_Ember", kind > 1.5f ? Color.black : s.ember * (1f - haze));
                m.SetFloat("_Reach", 5f);
            });
        }

        public static void Shells(string theme, Transform root, Style s, List<AreaLook.Swap> swaps)
        {
            var g = new GameObject("Sheets");
            g.transform.SetParent(root, false);
            var rs = new List<Renderer>(); var zs = new List<float>();
            void Earth(string part, float z, int order, float kind, float grow, float haze, float tint, float cover)
            {
                Material a = Ground(theme, part, false, s, kind, grow, haze, tint, cover), b = Ground(theme, part, true, s, kind, grow, haze, tint, cover);
                Renderer r = Sheet(g.transform, part, a, order);
                rs.Add(r); zs.Add(z); swaps.Add(new AreaLook.Swap { renderer = r, barren = a, restored = b });
            }
            Earth("Far", 13f, SortOrder.FarGround, 0f, 0.5f, 0.6f, 0.8f, 1.2f);
            Earth("Deep", 6.5f, SortOrder.DeepGround, 0f, 0.35f, 0.34f, 0.8f, 1.2f);
            Earth("Wall", 4f, SortOrder.BackWall, 1f, 0f, 0.1f, 0.62f, 0f);
            Earth("Ledge", 2f, SortOrder.Ledge, 0f, 0.12f, 0.06f, 0.72f, 1f);
            Earth("Main", 0f, SortOrder.Terrain, 0f, 0f, 0f, 1f, 1f);
            Earth("Fore", -7f, SortOrder.Foreground + 2, 2f, -2.6f, 0f, 0.3f, 0f);
            void Air(string part, float z, int order, bool ray, float scale, float speed, float par, float low, float power)
            {
                Material Make(Look l, string sf) => SpriteSheets.Make($"Air_{theme}_{part}{sf}", "SON/Air", m =>
                {
                    Color c = ray ? l.ray : l.fog; c.a = (ray ? l.rays : l.mist) * power;
                    m.SetColor("_BaseColor", c); m.SetFloat("_Kind", ray ? 1f : 0f); m.SetFloat("_Scale", scale); m.SetFloat("_Speed", speed); m.SetFloat("_Par", par); m.SetFloat("_Low", low);
                    m.SetFloat("_Dst", (float)(ray ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
                });
                Material a = Make(s.barren, ""), b = Make(s.restored, "_R");
                Renderer r = Sheet(g.transform, part, a, order);
                rs.Add(r); zs.Add(z); swaps.Add(new AreaLook.Swap { renderer = r, barren = a, restored = b });
            }
            int gap = s.hall != null && !s.open && theme != "NgoaiO" ? 20 : 0;
            Air("MistFar", 39f, SortOrder.Backdrop + gap + 7, false, 0.013f, 1.4f, 0.8f, 0.85f, 1.1f);
            Air("RaysFar", 38f, SortOrder.Backdrop + 38, true, 0.02f, 1f, 0.66f, 0f, 0.5f);
            Air("MistDeep", 5f, SortOrder.DeepGround + 3, false, 0.02f, 0.9f, 0f, 0.7f, 0.9f);
            Air("Rays", 3f, SortOrder.Ledge - 2, true, 0.026f, 1f, 0f, 0f, 0.5f);
            Air("MistFront", -3f, SortOrder.Foreground - 2, false, 0.026f, 1.8f, 0f, 1f, 0.4f);
            Air("RaysFront", -4f, SortOrder.Foreground - 1, true, 0.022f, 1f, 0f, 0f, 0.2f);
            g.AddComponent<CameraSheets>().Configure(rs.ToArray(), zs.ToArray());
        }

        // ---------- cây cỏ ----------

        public static void Decor(LevelFile l, TextAsset level, Transform root, Transform barren, Transform restored, Style s)
        {
            string t = l.theme;
            Texture2D atlas = SpriteSheets.Tex($"{SpriteSheets.DecorDir}/Decor_{t}.png");
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>($"{SpriteSheets.DecorDir}/Decor_{t}.json");
            AreaDecor.LayerStyle Of(string n, float z, int order, float haze, float grey, float lit = 1f, float fade = 1f) => new AreaDecor.LayerStyle
            {
                z = z, order = order,
                material = SpriteSheets.Make($"Flora_{t}_{n}", "SON/Flora", m => { m.SetTexture("_BaseMap", atlas); m.SetColor("_BaseColor", new Color(grey, grey, grey)); m.SetFloat("_Haze", haze); m.SetFloat("_Lit", lit); m.SetFloat("_Fade", fade); }),
            };
            var g = new GameObject("Decor");
            g.transform.SetParent(root, false);
            var d = g.AddComponent<AreaDecor>();
            d.Configure(level, json, new[]
            {
                Of("Far", 6.4f, SortOrder.DeepGround + 1, 0.32f, 0.85f), Of("Back", 2f, SortOrder.Ledge + 1, 0.08f, 0.85f), Of("Behind", 0.6f, SortOrder.Props + 2, 0f, 1f),
                Of("Edge", -0.05f, SortOrder.Hazard - 1, 0f, 1f), Of("Front", -0.6f, SortOrder.Player + 6, 0f, 1f), Of("Fore", -8f, SortOrder.Foreground + 3, 0f, 0.5f, 0.35f),
            }, g.transform, barren, restored, s.grass, s.bush, s.hang, s.trees, s.fore);
            d.Build();
        }

        // ---------- nước ----------

        static Material Water(string name, bool fall, Color shallow, Color body, Color foam, float self, float speed) => SpriteSheets.Make($"Water_{name}{(fall ? "_Fall" : "")}", "SON/Water", m =>
        {
            m.SetFloat("_Kind", fall ? 1f : 0f); m.SetColor("_Shallow", shallow); m.SetColor("_Body", body); m.SetColor("_Foam", foam); m.SetFloat("_Self", self); m.SetFloat("_Speed", speed);
        });

        static Material Kind(int k, bool fall)
        {
            switch (k)
            {
                case 2: return Water("Murky", fall, new Color(0.62f, 0.7f, 0.42f, 0.62f), new Color(0.16f, 0.24f, 0.16f, 0.88f), new Color(0.86f, 0.9f, 0.68f), 0.05f, 0.8f);
                case 3: return Water("Molten", fall, new Color(0.86f, 0.3f, 0.07f, 0.92f), new Color(0.3f, 0.07f, 0.04f, 0.92f), new Color(1.35f, 0.78f, 0.28f), 0.9f, 0.42f);
                case 4: return Water("Ink", fall, new Color(0.52f, 0.42f, 0.86f, 0.72f), new Color(0.16f, 0.12f, 0.36f, 0.92f), new Color(0.9f, 0.84f, 1.1f), 0.3f, 0.7f);
                case 5: return Water("Toxic", fall, new Color(0.3f, 0.56f, 0.16f, 0.9f), new Color(0.03f, 0.12f, 0.06f, 0.97f), new Color(0.72f, 1f, 0.36f), 0.32f, 0.5f);
                case 6: return Water("Dusk", fall, new Color(0.62f, 0.5f, 0.56f, 0.5f), new Color(0.13f, 0.09f, 0.16f, 0.88f), new Color(1f, 0.82f, 0.76f), 0f, 0.6f);
                case 7: return Water("Deep", fall, new Color(0.3f, 0.72f, 0.82f, 0.34f), new Color(0.03f, 0.2f, 0.32f, 0.5f), new Color(0.9f, 1f, 1f), 0.1f, 0.9f);
                case 8: return Water("Quicksand", fall, new Color(0.88f, 0.62f, 0.28f, 0.96f), new Color(0.36f, 0.2f, 0.09f, 0.98f), new Color(1.15f, 0.9f, 0.54f), 0.05f, 0.24f);
                default: return Water("Clear", fall, new Color(0.5f, 0.9f, 0.88f, 0.5f), new Color(0.05f, 0.3f, 0.36f, 0.8f), new Color(0.94f, 1f, 1f), 0.08f, 1f);
            }
        }

        /// <summary>Tàn lửa bay lên trong luồng khí nóng.</summary>
        public static void Rise(Transform p, Rect area)
        {
            Material m = SpriteSheets.Mat("MoteGlow", "SON/World", SpriteSheets.Tex(SpriteSheets.DecorDir + "/Mote.png"), true);
            ParticleSystem ps = Particles("Rise", p, m, SortOrder.Player + 3, -0.4f, 0.5f, 2.6f);
            ps.transform.position = new Vector3(area.center.x, area.yMin + 0.5f, 0f);
            var main = ps.main; main.loop = true; main.playOnAwake = true; main.prewarm = true; main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.4f); main.startColor = new Color(1f, 0.62f, 0.3f, 0.9f);
            var em = ps.emission; em.enabled = true; em.rateOverTime = 5f + area.width * 1.4f;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(area.width * 0.85f, 1f, 1f);
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(0f, 0f); v.y = new ParticleSystem.MinMaxCurve(area.height * 0.22f, area.height * 0.4f); v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var li = ps.limitVelocityOverLifetime; li.enabled = false;
        }

        static ParticleSystem Splash(Transform root)
        {
            Transform t = root.Find("Splash");
            if (t != null) return t.GetComponent<ParticleSystem>();
            Material m = SpriteSheets.Make("Drop", "SON/World", q => { q.SetTexture("_BaseMap", SpriteSheets.Tex(SpriteSheets.DecorDir + "/Mote.png")); q.SetColor("_BaseColor", new Color(0.9f, 1f, 1f, 0.85f)); Blend(q, false); });
            return Particles("Splash", root, m, SortOrder.Player + 7, 2.4f, 0f, 0.7f);
        }

        /// <summary>Một vạt nước; <paramref name="top"/> là mặt nước. kind 5 = dịch độc.</summary>
        public static WaterSheet Pool(Transform parent, Transform root, float x, float top, float w, float depth, int kind, float fallAt, float thick)
        {
            var g = new GameObject(kind == 5 ? "ToxicWater" : "Water");
            g.transform.SetParent(parent, false);
            g.transform.position = new Vector3(x, top, -0.3f);
            var ws = g.AddComponent<WaterSheet>();
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = Kind(kind, false); r.sortingOrder = SortOrder.Player + 4; r.shadowCastingMode = ShadowCastingMode.Off;
            ws.Configure(w, depth, fallAt, thick, Splash(root));
            return ws;
        }

        static void Fall(Transform parent, float x, float top, float bottom, float w, float z, int order, int kind)
        {
            var g = new GameObject("Waterfall");
            g.transform.SetParent(parent, false);
            g.transform.position = new Vector3(x, bottom, z);
            var ft = g.AddComponent<FallSheet>();
            ft.Configure(w, top - bottom);
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = Kind(kind, true); r.sortingOrder = order; r.shadowCastingMode = ShadowCastingMode.Off;
        }

        static float Hash(int x, int y, int s) => Mathf.Repeat(Mathf.Sin(x * 12.9898f + y * 78.233f + s * 37.719f) * 43758.547f, 1f);
        static float D(float x) => 0.42f * Mathf.Sin(x * 0.131f + 1.3f) + 0.24f * Mathf.Sin(x * 0.287f + 4.1f) + 0.10f * Mathf.Sin(x * 0.61f); // khớp SonCommon.hlsl

        /// <summary>Thác đổ từ vách và trần, vũng nước ở chỗ trũng. Trả về số thác và số vũng.</summary>
        public static (int falls, int pools) Waters(LevelFile l, Transform root, Transform barren, Transform restored, Style s)
        {
            if (s.fall == 0) return (0, 0);
            int nf = 0, np = 0;
            var used = new List<Vector2>();
            bool Air(int x, int y) { char c = l.At(x, y); return c == '.' || c == ' ' || c == '-'; }
            bool Far(Vector2 p, float r) { foreach (Vector2 q in used) if ((q - p).sqrMagnitude < r * r) return false; return true; }
            void Both(System.Action<Transform, int> make) { if (s.dryFalls) make(barren, s.fall); make(restored, s.fall == 3 && l.theme == "Than" ? 3 : 1); }
            // vách đứng: nước tràn qua mép
            for (int y = 1; y < l.h - 4; y++)
                for (int x = 2; x < l.w - 2; x++)
                {
                    if (!l.Solid(x, y - 1) || !Air(x, y)) continue;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if (s.fall == 3) continue; // kim loại nóng chỉ chảy ở tầng sau, không đổ xuống chỗ SON đứng
                        int h = 0;
                        while (h < 14 && l.Solid(x + side, y + h) && Air(x, y + h)) h++;
                        if (h < 4 || h >= 14 || !Air(x + side, y + h) || !Air(x, y + h)) continue;
                        var at = new Vector2(x * T, y * T);
                        if (Hash(x, y, 31) > 0.75f || !Far(at, 34f)) continue;
                        used.Add(at);
                        float w = 1.9f + Hash(x, y, 32) * 1.3f, cx = (side < 0 ? x * T : (x + 1) * T) - side * (w * 0.5f - 0.35f);
                        Both((p, k) => Fall(p, cx, (y + h) * T + 0.25f, y * T - 0.3f, w, 0.3f, SortOrder.Props + 3, k));
                        nf++;
                    }
                }
            // từ trần: chảy ở tầng sau, khuất dần vào bệ đất phía sau
            for (int y = 1; y < l.h - 6; y++)
                for (int x = 3; x < l.w - 3; x++)
                {
                    if (!l.Solid(x, y - 1) || !Air(x, y) || !Air(x - 1, y) || !Air(x + 1, y)) continue;
                    int h = 0;
                    while (h < 20 && Air(x, y + h)) h++;
                    if (h < 6 || h >= 20 || !l.Solid(x, y + h)) continue;
                    var at = new Vector2(x * T, (y + h * 0.5f) * T);
                    if (Hash(x, y, 33) > 0.3f || !Far(at, s.fall == 3 ? 78f : 52f)) continue;
                    used.Add(at);
                    float w = 1.6f + Hash(x, y, 34) * 2.2f;
                    Both((p, k) => Fall(p, (x + 0.5f) * T, (y + h) * T + 0.6f, y * T - 0.8f, w, 3f, SortOrder.Ledge - 1, k));
                    nf++;
                }
            if (!s.puddles) return (nf, 0);
            // vũng ở chỗ đất lượn xuống
            for (int y = 1; y < l.h - 3; y++)
                for (int x = 1; x < l.w - 1; x++)
                {
                    if (!l.Solid(x, y - 1) || !Air(x, y)) continue;
                    int n = 0;
                    while (x + n < l.w - 1 && l.Solid(x + n, y - 1) && Air(x + n, y) && Air(x + n, y + 1)) n++;
                    if (n >= 5)
                    {
                        float x0 = x * T + 1f, x1 = (x + n) * T - 1f;
                        float last = x0;
                        for (float u = x0 + 1.5f; u < x1 - 1.5f; u += 0.5f)
                        {
                            float d = D(u);
                            if (D(u - 0.5f) < d || D(u + 0.5f) < d || D(u - 3f) < d || D(u + 3f) < d || u < last) continue;
                            float ha = d, hb = d; // bờ cao nhất hai bên trong tầm 13 u
                            for (float q = 0f; q < 13f; q += 0.25f) { if (u - q > x0) ha = Mathf.Max(ha, D(u - q)); if (u + q < x1) hb = Mathf.Max(hb, D(u + q)); }
                            float lv = Mathf.Min(Mathf.Min(ha, hb) - 0.04f, d + 0.95f), a = u, b = u;
                            while (a > x0 && D(a - 0.25f) < lv) a -= 0.25f;
                            while (b < x1 && D(b + 0.25f) < lv) b += 0.25f;
                            a = Mathf.Max(x0, a - 0.25f); b = Mathf.Min(x1, b + 0.25f);
                            if (b - a < 4f || Hash((int)u, y, 41) > 0.62f) continue;
                            last = b;
                            float mid = (a + b) * 0.5f, top = y * T + lv - D(mid);
                            bool falls = false; float at = -1f;
                            foreach (Vector2 q in used) if (Mathf.Abs(q.y - y * T) < 1f && q.x > a && q.x < b) { falls = true; at = q.x - a; }
                            Transform[] ps = { barren, restored };
                            foreach (Transform p in ps) Pool(p, root, a, top, b - a, 1.1f, p != barren ? 1 : s.fall == 2 ? 2 : l.theme == "HoangMac" ? 6 : s.fall == 3 ? 3 : 1, falls ? at : -1f, 1f);
                            np++;
                        }
                    }
                    x += Mathf.Max(0, n - 1);
                }
            return (nf, np);
        }
    }
}
