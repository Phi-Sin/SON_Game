using System;
using SON.Core;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Chiêu của các boss khổng lồ. Thêm chiêu mới ở cuối để không lệch số đã lưu trong asset.</summary>
    public enum ColossusMove { Slam, SlamOther, Sweep, SweepOther, Clap, Breath, Rain, Bolts, Rest, Stomp, Geyser, Dive }

    /// <summary>Danh tính của một boss khổng lồ: tên, nguyên tố, cờ, phân cảnh, hiệu ứng, phần thưởng. Mặc định là Goblin Thép.</summary>
    [Serializable]
    public class BossIdentity
    {
        public string name = "Goblin Thép Khổng Lồ", flag = "boss_goblin";
        public ElementType element = ElementType.Kim;
        [Tooltip("Nguyên tố của hơi thở và mưa đạn.")] public ElementType rainElement = ElementType.Hoa;
        [Tooltip("Tiền tố phân cảnh: <scene>_wake, _phase2, _phase3, _finish.")] public string scene = "boss";
        public string fightMusic = "music_boss_fight", afterMusic = "music_ruins";
        public string boltClip = "fx_bolt", burnVfx = "hoa_impact";
        public string heart = "goblin_heart", drop = "kim_ore";
        public string armorLabel = "Giáp quá dày";
        public string weakHint = "Phá hết các tinh thể xanh trên người nó", openHint = "Nó gục rồi! Lõi lò đang mở, xả hết đòn đi";
        public string downTitle = "Goblin Thép đã ngã", rewardTitle = "Nhận Tim Goblin Thép";
        [Tooltip("Mỗi lần đứng dậy đổi sang một nguyên tố khác theo vòng Kim, Mộc, Thổ, Thủy, Hỏa (chỉ Hỗn Mang Lõi).")] public bool cycle;
        [Tooltip("Hiệu ứng của cột trồi lên khỏi sàn (chiêu Geyser).")] public string geyserVfx = "hoa_ult";
        public Color spark = new Color(1f, 0.72f, 0.36f), glow = new Color(1f, 0.62f, 0.28f);
    }

    /// <summary>Số liệu trận Goblin Thép Khổng Lồ: chuỗi chiêu, nhịp báo trước, sát thương, máu điểm yếu, thời gian gục.</summary>
    [CreateAssetMenu(menuName = "SON/Chapter/Colossus Tuning")]
    public class ColossusTuningSO : ScriptableObject
    {
        [Serializable] public struct Beat
        {
            public ColossusMove move;
            [Tooltip("Bao lâu sau khi ra chiêu này thì ra chiêu kế (chiêu chồng lên nhau thành chuỗi).")] public float next;
            public Beat(ColossusMove m, float n) { move = m; next = n; }
        }
        [Serializable] public struct Combo { public Beat[] beats; }
        [Serializable] public class Phase
        {
            [Tooltip("Số điểm yếu mọc ra, theo thứ tự gắn trên thân (dễ tới trước).")] public int weakPoints = 5;
            public float weakHp = 70f;
            [Tooltip("Nhân mọi khoảng báo trước. Nhỏ hơn thì gấp hơn.")] public float pace = 1f;
            public float stay = 1.7f, collapse = 8f;
            public Combo[] combos = Array.Empty<Combo>();
        }

        public BossIdentity id = new BossIdentity();
        public float hp = 1200f;
        [Tooltip("Máu còn lại thì sang phase kế.")] public float[] thresholds = { 0.66f, 0.33f };
        public Phase[] phases = Array.Empty<Phase>();

        [Header("Đập")]
        public float slamAim = 1.05f, slamLock = 0.3f, slamFall = 0.12f;
        public Vector2 slamSize = new Vector2(10.5f, 10f);
        public float slamDamage = 22f, waveDamage = 13f, waveSpeed = 14f;
        [Header("Quét sàn (đứng cao hơn sweepHeight là an toàn)")]
        public float sweepWind = 1.35f, sweepSpeed = 40f, sweepHeight = 6.5f, sweepWidth = 9f, sweepDamage = 18f;
        [Header("Kẹp hai tay (đánh người đứng trên cao)")]
        public float clapWind = 1.05f, clapDamage = 22f;
        public Vector2 clapSize = new Vector2(16f, 13f);
        [Header("Phun lửa dọc sàn")]
        public float breathWind = 1.15f, breathSpeed = 30f, breathHeight = 3.4f, breathDamage = 15f, breathTired = 3.2f;
        [Header("Mưa than, bi thép")]
        public int rainCount = 9, boltFans = 2;
        [Header("Nhảy dậm, cột trồi, lặn xuống")]
        public float stompWind = 0.9f, stompHeight = 9f;
        public int geysers = 5;
        public float geyserWarn = 0.75f, geyserGap = 0.17f, geyserStep = 6.5f, geyserHeight = 13f, geyserDamage = 16f;
        public float diveWait = 1.5f, diveDamage = 20f;
        public float rainGap = 0.16f, shotDamage = 10f, rainSpeed = 15f, boltSpeed = 14f;

        void Reset() => Defaults();

        /// <summary>Số liệu gốc của từng boss; id như trong bản đồ.</summary>
        public void Defaults(string boss)
        {
            Defaults();
            if (boss == "goblin") return;
            Beat B(ColossusMove m, float n) => new Beat(m, n);
            Combo C(params Beat[] b) => new Combo { beats = b };
            const ColossusMove Sl = ColossusMove.Slam, So = ColossusMove.SlamOther, Sw = ColossusMove.Sweep, Se = ColossusMove.SweepOther, Cl = ColossusMove.Clap, Br = ColossusMove.Breath, Ra = ColossusMove.Rain, Bo = ColossusMove.Bolts, Re = ColossusMove.Rest, St = ColossusMove.Stomp, Ge = ColossusMove.Geyser, Di = ColossusMove.Dive;
            switch (boss)
            {
                case "vien": // nhanh hơn Goblin, hay dậm nhảy, gọi rễ trồi dưới chân SON
                    id = new BossIdentity
                    {
                        name = "Cự Viên Cổ Thụ", flag = "boss_vien", element = ElementType.Moc, rainElement = ElementType.Moc, scene = "vien", fightMusic = "music_moc_boss", afterMusic = "music_moc_roots",
                        boltClip = "fx_thorn", burnVfx = "shatter_moc", geyserVfx = "moc_ult", heart = "tim_vien", drop = "sat_re", armorLabel = "Vỏ cây quá dày",
                        weakHint = "Phá hết các nụ độc mọc trên người nó", openHint = "Nó gục rồi! Tim cây đang hở, xả hết đòn đi", downTitle = "Cự Viên đã ngủ yên", rewardTitle = "Nhận Tim Cự Viên",
                        spark = new Color(0.72f, 1f, 0.45f), glow = new Color(0.62f, 1f, 0.42f),
                    };
                    hp = 1900f; slamAim = 0.92f; slamDamage = 26f; waveDamage = 15f; sweepDamage = 21f; clapDamage = 25f; breathDamage = 17f; shotDamage = 12f; sweepSpeed = 44f;
                    phases = new[]
                    {
                        new Phase { weakPoints = 5, weakHp = 95f, pace = 0.96f, stay = 1.9f, collapse = 8f, combos = new[] { C(B(St, 2.3f), B(Sl, 2.4f), B(Re, 0.9f)), C(B(Ge, 2.4f), B(Sw, 2.8f), B(Re, 0.8f)), C(B(Br, 4.2f), B(So, 2.4f), B(Re, 0.9f)), C(B(Sl, 1.3f), B(So, 1.9f), B(Ge, 2.6f), B(Re, 0.9f)) } },
                        new Phase { weakPoints = 7, weakHp = 95f, pace = 0.86f, stay = 1.6f, collapse = 7.5f, combos = new[] { C(B(Sl, 1f), B(So, 1.2f), B(St, 2.6f), B(Re, 0.8f)), C(B(Ge, 1.5f), B(Cl, 2.2f), B(Re, 0.8f)), C(B(Ra, 1f), B(St, 2f), B(Sw, 2.4f), B(Re, 0.8f)), C(B(Br, 2.4f), B(Ge, 2.4f), B(Re, 0.9f)) } },
                        new Phase { weakPoints = 9, weakHp = 90f, pace = 0.76f, stay = 1.35f, collapse = 7f, combos = new[] { C(B(St, 1.4f), B(St, 1.6f), B(Ge, 2.2f), B(Re, 0.8f)), C(B(Sw, 1.4f), B(Se, 1.8f), B(Ge, 1f), B(Sl, 2.2f), B(Re, 0.8f)), C(B(Cl, 1.7f), B(Ra, 0.8f), B(Br, 2.6f), B(Re, 0.9f)), C(B(Bo, 0.9f), B(Sl, 0.9f), B(So, 1f), B(St, 2.4f), B(Re, 0.9f)) } },
                    };
                    break;
                case "ret": // chui xuống đất rồi trồi lên đúng chỗ SON đứng, quét thấp liên tục
                    id = new BossIdentity
                    {
                        name = "Cự Rết Lòng Núi", flag = "boss_ret", element = ElementType.Tho, rainElement = ElementType.Tho, scene = "ret", fightMusic = "music_tho_boss", afterMusic = "music_tho_cave",
                        boltClip = "fx_thorn", burnVfx = "shatter_tho", geyserVfx = "tho_ult", heart = "tim_ret", drop = "quang_sau", armorLabel = "Đốt giáp quá cứng",
                        weakHint = "Đập vỡ các khớp hổ phách trên mình nó", openHint = "Nó gục rồi! Lõi đất đang hở, xả hết đòn đi", downTitle = "Cự Rết đã nằm yên", rewardTitle = "Nhận Tim Cự Rết",
                        spark = new Color(1f, 0.8f, 0.4f), glow = new Color(1f, 0.76f, 0.32f),
                    };
                    hp = 2900f; slamAim = 0.88f; slamDamage = 31f; waveDamage = 18f; sweepDamage = 26f; clapDamage = 30f; breathDamage = 20f; shotDamage = 15f; diveDamage = 30f; geyserDamage = 20f; sweepSpeed = 46f;
                    phases = new[]
                    {
                        new Phase { weakPoints = 5, weakHp = 145f, pace = 0.94f, stay = 1.8f, collapse = 8f, combos = new[] { C(B(Di, 4.4f), B(Re, 0.8f)), C(B(Sl, 1.5f), B(So, 2.2f), B(Re, 0.8f)), C(B(Sw, 2.4f), B(Ge, 2.4f), B(Re, 0.9f)), C(B(Br, 3.6f), B(Ra, 1.6f), B(Re, 0.9f)), C(B(Ra, 1.2f), B(Sl, 2.2f), B(Re, 0.8f)) } },
                        new Phase { weakPoints = 7, weakHp = 145f, pace = 0.84f, stay = 1.5f, collapse = 7.5f, combos = new[] { C(B(Di, 3.8f), B(Ge, 2.2f), B(Re, 0.8f)), C(B(Sw, 1.5f), B(Se, 1.9f), B(Sl, 1.8f), B(Re, 0.8f)), C(B(St, 1.7f), B(Ge, 1.6f), B(So, 2f), B(Re, 0.8f)), C(B(Br, 2.6f), B(Ra, 1.6f), B(Cl, 2.2f), B(Re, 0.9f)) } },
                        new Phase { weakPoints = 9, weakHp = 140f, pace = 0.75f, stay = 1.3f, collapse = 7f, combos = new[] { C(B(Di, 3.4f), B(Di, 3.6f), B(Re, 0.9f)), C(B(Ge, 1.1f), B(Sw, 1.4f), B(Se, 1.8f), B(St, 2.2f), B(Re, 0.8f)), C(B(Sl, 0.9f), B(So, 1f), B(Cl, 1.9f), B(Ge, 2f), B(Re, 0.8f)), C(B(Ra, 0.8f), B(Br, 2.4f), B(Di, 3.8f), B(Re, 0.9f)) } },
                    };
                    break;
                case "megalo": // hung hãn nhất về hơi thở và cú đớp từ dưới sàn, dội mưa nước từ mái vòm
                    id = new BossIdentity
                    {
                        name = "Megalodon Thành Chìm", flag = "boss_megalo", element = ElementType.Thuy, rainElement = ElementType.Thuy, scene = "megalo", fightMusic = "music_thuy_boss", afterMusic = "music_thuy_deep",
                        boltClip = "fx_bolt", burnVfx = "shatter_thuy", geyserVfx = "thuy_ult", heart = "tim_ca", drop = "san_ho_thep", armorLabel = "Da cá trơn tuột",
                        weakHint = "Bẻ các ngạnh san hô mọc trên người nó", openHint = "Nó mắc cạn rồi! Lõi nước đang hở, xả hết đòn đi", downTitle = "Megalodon đã lặng", rewardTitle = "Nhận Tim Megalodon",
                        spark = new Color(0.6f, 0.95f, 1f), glow = new Color(0.4f, 0.9f, 1f),
                    };
                    hp = 4200f; slamAim = 0.84f; slamDamage = 36f; waveDamage = 22f; sweepDamage = 30f; clapDamage = 35f; breathDamage = 25f; shotDamage = 18f; diveDamage = 36f; geyserDamage = 24f; sweepSpeed = 48f; rainCount = 12;
                    phases = new[]
                    {
                        new Phase { weakPoints = 5, weakHp = 210f, pace = 0.92f, stay = 1.7f, collapse = 8f, combos = new[] { C(B(Br, 3.4f), B(Sl, 2.2f), B(Re, 0.8f)), C(B(Di, 4.2f), B(Re, 0.8f)), C(B(Ra, 1.2f), B(Sw, 2.4f), B(Re, 0.8f)), C(B(Ge, 1.8f), B(Cl, 2.4f), B(Re, 0.9f)) } },
                        new Phase { weakPoints = 7, weakHp = 210f, pace = 0.82f, stay = 1.45f, collapse = 7.5f, combos = new[] { C(B(Di, 3.6f), B(Ra, 1.2f), B(Sl, 2f), B(Re, 0.8f)), C(B(Br, 2.4f), B(Ge, 1.8f), B(Re, 0.8f)), C(B(Sw, 1.4f), B(Se, 1.6f), B(Cl, 2.2f), B(Re, 0.8f)), C(B(Bo, 1f), B(St, 2f), B(Ge, 2f), B(Re, 0.9f)) } },
                        new Phase { weakPoints = 9, weakHp = 200f, pace = 0.73f, stay = 1.25f, collapse = 7f, combos = new[] { C(B(Di, 3.2f), B(Br, 2.4f), B(Di, 3.6f), B(Re, 0.9f)), C(B(Ra, 0.6f), B(Sl, 1f), B(So, 1f), B(Ge, 2f), B(Re, 0.8f)), C(B(St, 1.3f), B(Sw, 1.4f), B(Se, 1.8f), B(Re, 0.8f)), C(B(Cl, 1.6f), B(Bo, 0.9f), B(Br, 2.6f), B(Re, 0.9f)) } },
                    };
                    break;
                case "phuong": // đánh theo nhịp cánh: quét đôi, dậm, mưa lông lửa không ngớt
                    id = new BossIdentity
                    {
                        name = "Hỏa Phượng", flag = "boss_phuong", element = ElementType.Hoa, rainElement = ElementType.Hoa, scene = "phuong", fightMusic = "music_hoa_boss", afterMusic = "music_hoa_volcano",
                        boltClip = "fx_bolt", burnVfx = "hoa_impact", geyserVfx = "hoa_ult", heart = "tim_phuong", drop = "than_loi_do", armorLabel = "Lông lửa hất văng đòn đánh",
                        weakHint = "Dập các hòn than đen bám trên lông nó", openHint = "Lửa nó tắt rồi! Tim phượng đang hở, xả hết đòn đi", downTitle = "Hỏa Phượng đã khép cánh", rewardTitle = "Nhận Tim Hỏa Phượng",
                        spark = new Color(1f, 0.7f, 0.3f), glow = new Color(1f, 0.56f, 0.2f),
                    };
                    hp = 5800f; slamAim = 0.8f; slamDamage = 41f; waveDamage = 25f; sweepDamage = 35f; clapDamage = 40f; breathDamage = 28f; shotDamage = 20f; diveDamage = 38f; geyserDamage = 28f; sweepSpeed = 50f; rainCount = 14; boltFans = 3;
                    phases = new[]
                    {
                        new Phase { weakPoints = 5, weakHp = 290f, pace = 0.9f, stay = 1.6f, collapse = 8f, combos = new[] { C(B(Sw, 1.6f), B(Se, 2.2f), B(Re, 0.8f)), C(B(Ra, 1f), B(St, 2.2f), B(Re, 0.8f)), C(B(Bo, 1.2f), B(Sl, 2f), B(Re, 0.8f)), C(B(Br, 3f), B(Ge, 2.2f), B(Re, 0.9f)) } },
                        new Phase { weakPoints = 7, weakHp = 290f, pace = 0.8f, stay = 1.35f, collapse = 7.5f, combos = new[] { C(B(St, 1.4f), B(St, 1.6f), B(Ra, 1.6f), B(Re, 0.8f)), C(B(Sw, 1.3f), B(Se, 1.5f), B(Ge, 2f), B(Re, 0.8f)), C(B(Bo, 0.8f), B(Cl, 1.9f), B(Sl, 1.8f), B(Re, 0.8f)), C(B(Di, 3.6f), B(Br, 2.6f), B(Re, 0.9f)) } },
                        new Phase { weakPoints = 9, weakHp = 275f, pace = 0.71f, stay = 1.2f, collapse = 7f, combos = new[] { C(B(Ra, 0.5f), B(Sw, 1.2f), B(Se, 1.4f), B(St, 2f), B(Re, 0.8f)), C(B(Di, 3.2f), B(Ge, 1.2f), B(Cl, 2f), B(Re, 0.9f)), C(B(Bo, 0.7f), B(Sl, 0.8f), B(So, 0.9f), B(Bo, 1.4f), B(Re, 0.8f)), C(B(Br, 2f), B(St, 1.4f), B(Ge, 2.2f), B(Re, 0.9f)) } },
                    };
                    break;
                case "honmang": // mọi chiêu của năm boss trước, mỗi lần đứng dậy là một nguyên tố khác
                    id = new BossIdentity
                    {
                        name = "Hỗn Mang Lõi", flag = "boss_honmang", element = ElementType.Kim, rainElement = ElementType.Hoa, scene = "honmang", fightMusic = "music_final_boss", afterMusic = "music_core", cycle = true,
                        boltClip = "fx_bolt", burnVfx = "react_wildfire", geyserVfx = "hoa_ult", heart = "loi_dia_cau", drop = "thep_nguyen_sinh", armorLabel = "Giáp Hỗn Mang nuốt mất đòn đánh",
                        weakHint = "Phá các mắt hỗn mang trên người nó. Nó đang đổi nguyên tố", openHint = "Giáp vỡ rồi! Dùng hệ khắc nó, xả hết đòn đi", downTitle = "Hỗn Mang Lõi đã tan", rewardTitle = "Nhận Lõi Địa Cầu",
                        spark = new Color(0.94f, 0.76f, 1f), glow = new Color(0.86f, 0.6f, 1f),
                    };
                    hp = 7600f; slamAim = 0.78f; slamDamage = 45f; waveDamage = 28f; sweepDamage = 38f; clapDamage = 44f; breathDamage = 30f; shotDamage = 22f; diveDamage = 42f; geyserDamage = 30f; sweepSpeed = 52f; rainCount = 14; boltFans = 3;
                    phases = new[]
                    {
                        new Phase { weakPoints = 5, weakHp = 360f, pace = 0.88f, stay = 1.55f, collapse = 8.5f, combos = new[] { C(B(Sl, 1.2f), B(So, 1.4f), B(Cl, 2.2f), B(Re, 0.8f)), C(B(St, 1.8f), B(Ge, 2.2f), B(Re, 0.8f)), C(B(Di, 4f), B(Re, 0.8f)), C(B(Br, 2.8f), B(Ra, 1.8f), B(Re, 0.9f)) } },
                        new Phase { weakPoints = 7, weakHp = 360f, pace = 0.78f, stay = 1.3f, collapse = 8f, combos = new[] { C(B(Sw, 1.3f), B(Se, 1.5f), B(St, 2f), B(Re, 0.8f)), C(B(Di, 3.4f), B(Ge, 1.4f), B(Sl, 1.8f), B(Re, 0.8f)), C(B(Bo, 0.8f), B(Ra, 0.8f), B(Cl, 2f), B(Re, 0.8f)), C(B(Br, 2.2f), B(Sl, 1f), B(So, 1.8f), B(Re, 0.9f)) } },
                        new Phase { weakPoints = 9, weakHp = 340f, pace = 0.69f, stay = 1.15f, collapse = 7.5f, combos = new[] { C(B(Di, 3f), B(St, 1.4f), B(Ge, 1.2f), B(Sw, 1.8f), B(Re, 0.9f)), C(B(Ra, 0.5f), B(Bo, 0.8f), B(Sl, 0.8f), B(So, 0.9f), B(Cl, 2f), B(Re, 0.9f)), C(B(St, 1.2f), B(St, 1.3f), B(Br, 2.4f), B(Re, 0.9f)), C(B(Sw, 1.1f), B(Se, 1.3f), B(Di, 3.4f), B(Ge, 2f), B(Re, 0.9f)) } },
                    };
                    break;
                default: throw new ArgumentException("Boss lạ: " + boss);
            }
        }

        public void Defaults()
        {
            Beat B(ColossusMove m, float n) => new Beat(m, n);
            Combo C(params Beat[] b) => new Combo { beats = b };
            const ColossusMove Sl = ColossusMove.Slam, So = ColossusMove.SlamOther, Sw = ColossusMove.Sweep, Se = ColossusMove.SweepOther, Cl = ColossusMove.Clap, Br = ColossusMove.Breath, Ra = ColossusMove.Rain, Bo = ColossusMove.Bolts, Re = ColossusMove.Rest;
            phases = new[]
            {
                new Phase { weakPoints = 5, weakHp = 70f, pace = 1f, stay = 2f, collapse = 8f, combos = new[]
                {
                    C(B(Sl, 1.7f), B(So, 2.6f), B(Re, 0.9f)), C(B(Sw, 2.9f), B(So, 2.6f), B(Re, 0.8f)), C(B(Br, 4.4f), B(Sl, 2.4f), B(Re, 0.9f)), C(B(Bo, 1.6f), B(Sl, 1.5f), B(So, 2.8f), B(Re, 1f)),
                } },
                new Phase { weakPoints = 7, weakHp = 70f, pace = 0.88f, stay = 1.7f, collapse = 7.5f, combos = new[]
                {
                    C(B(Sl, 1.1f), B(So, 1.6f), B(Sl, 2.6f), B(Re, 0.8f)), C(B(Ra, 1f), B(Sw, 2.2f), B(So, 2.4f), B(Re, 0.8f)), C(B(Cl, 2.2f), B(Sw, 2.4f), B(Re, 0.8f)), C(B(Br, 2.2f), B(Sl, 1.6f), B(So, 2.6f), B(Re, 0.9f)),
                } },
                new Phase { weakPoints = 9, weakHp = 65f, pace = 0.78f, stay = 1.45f, collapse = 7f, combos = new[]
                {
                    C(B(Sw, 1.5f), B(Se, 2f), B(Ra, 0.8f), B(Sl, 2.4f), B(Re, 0.8f)), C(B(Sl, 0.85f), B(So, 1.2f), B(Sl, 0.95f), B(So, 2.5f), B(Re, 0.9f)), C(B(Cl, 1.9f), B(Br, 2.4f), B(Sl, 2.2f), B(Re, 0.8f)), C(B(Bo, 0.9f), B(Cl, 1.9f), B(Sw, 1.8f), B(So, 2.4f), B(Re, 0.9f)),
                } },
            };
        }
    }
}
