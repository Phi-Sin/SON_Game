using System;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Chiêu của Goblin Thép Khổng Lồ.</summary>
    public enum ColossusMove { Slam, SlamOther, Sweep, SweepOther, Clap, Breath, Rain, Bolts, Rest }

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
        public float rainGap = 0.16f, shotDamage = 10f, rainSpeed = 15f, boltSpeed = 14f;

        void Reset() => Defaults();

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
