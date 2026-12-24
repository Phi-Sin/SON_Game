using System;
using SON.VFX;
using UnityEngine;

namespace SON.Combat
{
    /// <summary>Tay cầm: tay gần (một tay), tay xa (khiên, cung), cả hai (găng, song kiếm).</summary>
    public enum WeaponHand { Near, Far, Both }

    /// <summary>Kiểu chạy của một kỹ năng vũ khí; con số và hoạt ảnh nằm trong <see cref="WeaponSkill"/>.</summary>
    public enum WeaponSkillKind
    {
        /// <summary>Lướt tới, chém mọi thứ trên đường.</summary>
        Dash,
        /// <summary>Đánh quanh thân nhiều nhát.</summary>
        Spin,
        /// <summary>Thế đỡ: đòn trúng lúc này bị chặn, phản lại và làm choáng.</summary>
        Guard,
        /// <summary>Một đường dài trước mặt.</summary>
        Line,
        /// <summary>Bật lên rồi cắm xuống, sóng nện quanh chỗ đáp.</summary>
        Leap,
        /// <summary>Loạt đòn liên tiếp trước mặt.</summary>
        Flurry,
        /// <summary>Lách ra sau lưng mục tiêu gần nhất rồi đánh chí mạng.</summary>
        Blink,
        /// <summary>Bắn đạn: một hoặc nhiều viên, cùng lúc hoặc nối nhau.</summary>
        Shot,
        /// <summary>Mưa đạn rơi xuống một vùng phía trước.</summary>
        Rain,
    }

    /// <summary>Một nhịp của combo vũ khí. Khung cuối của clip này trùng khung đầu của clip kế nên chuỗi đòn chảy liền.</summary>
    [Serializable]
    public struct WeaponBeat
    {
        public VfxClipSO clip;
        [Tooltip("Hệ số nhân sát thương gốc.")]
        public float damage;
        [Tooltip("Lúc chém tới (giây, ở tốc độ đánh 1).")]
        public float hitAt;
        [Tooltip("Từ lúc này bấm tiếp thì sang nhịp kế (giây).")]
        public float next;
        [Tooltip("Vùng trúng trước mặt: dài × cao (u). Đòn quanh thân: rộng × cao.")]
        public Vector2 reach;
        public float knockback;
        [Tooltip("Lấn tới khi ra đòn (u/s); âm = lùi.")]
        public float step;
        [Tooltip("Trúng cả sau lưng.")]
        public bool around;
        [Tooltip("Vệt riêng của đòn đâm, nhuộm màu nguyên tố.")]
        public VfxClipSO streak;
        [Tooltip("Số viên bắn ra; 0 = cận chiến.")]
        public int shots;
        [Tooltip("Độ xòe giữa các viên (độ).")]
        public float spread;
    }

    [Serializable]
    public struct WeaponSkill
    {
        public string displayName;
        [TextArea] public string description;
        public WeaponSkillKind kind;
        public VfxClipSO clip;
        [Tooltip("Spirit (kỹ năng 1) hoặc Nộ Hoa (kỹ năng 2).")]
        public float cost;
        public float cooldown;
        public float damage;
        [Tooltip("Nhân riêng phần trừ giáp.")]
        public float armorScale;
        public int hits;
        public float interval;
        [Tooltip("Nhát đầu sau bao lâu (giây).")]
        public float delay;
        public Vector2 reach;
        [Tooltip("Choáng / trói bao lâu (giây).")]
        public float stun;
        public float root;
        public float knockback;
        [Tooltip("Thời lượng thế đỡ (giây).")]
        public float duration;
        [Tooltip("Đẩy SON lúc tung chiêu (u/s, x theo hướng mặt).")]
        public Vector2 push;
        public float spread;
        public VfxClipSO streak;
        public ProjectileSpec shot;
    }

    /// <summary>
    /// Một loại vũ khí: combo 3 nhịp, động tác thu thế (cũng là một đòn nối), hai kỹ năng riêng, hình 7 bậc.
    /// Nguyên tố không nằm ở đây mà do viên khảm trong ô trang bị. Asset: <c>Data/Weapons</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "SON/Combat/Weapon")]
    public class WeaponSO : ScriptableObject
    {
        [Tooltip("Khóa ổn định cho save.")]
        public string id = "kiem";
        public string displayName = "Kiếm";
        [TextArea] public string description;
        public bool ranged;
        public WeaponHand hand;
        [Tooltip("Góc cầm khi không ra đòn (độ, 0 = chĩa tới trước).")]
        public float restAngle = 60f;
        [Tooltip("Dời chỗ cầm so với bàn tay (u).")]
        public Vector2 gripOffset;
        [Tooltip("Thu phóng hình vũ khí.")]
        public float scale = 1f;
        [Tooltip("Khung ôm sát hình của từng bậc trong sheet, để vẽ biểu tượng.")]
        public RectInt[] iconRects;
        [Tooltip("Vẽ sau thân (đại bác vác vai) để không che mặt.")]
        public bool behind;

        string _shotSound;
        /// <summary>Khóa âm thanh khi bắn.</summary>
        public string ShotSound => _shotSound ??= "son_shot_" + id;

        [Header("Combo")]
        public WeaponBeat[] beats = Array.Empty<WeaponBeat>();
        [Tooltip("Thu thế sau nhịp cuối: vẫn vung vũ khí, bấm đánh trong lúc này thì combo quay lại nhịp 1 với đòn mạnh hơn.")]
        public WeaponBeat flow;
        [Tooltip("Đòn tráo: rút món này ra giữa combo.")]
        public WeaponBeat draw;
        public ProjectileSpec shot;
        [Tooltip("Chớp lửa ở nòng khi bắn (súng, nỏ, pháo).")]
        public bool muzzleFlash;

        [Header("Kỹ năng")]
        public WeaponSkill skill;
        public WeaponSkill burst;

        [Header("Hình: 7 khung = 7 bậc")]
        public VfxClipSO body;
        public VfxClipSO glow;
        public VfxClipSO myth;
        [Tooltip("Mũi vũ khí cách tay cầm bao xa ở bậc 1 và bậc 7 (u), để kéo vệt chém.")]
        public Vector2 tip = new Vector2(1.6f, 2.4f);
        [Tooltip("Vệt chém bắt đầu từ phần nào của lưỡi (0..1).")]
        [Range(0f, 1f)] public float trailFrom = 0.35f;
        [Tooltip("Côn: thêm một đốt nối xích, cách tay cầm bao xa.")]
        public bool flail;
        public float flailLink = 1.2f;
        [Tooltip("Đầu dây cung ở bậc 1 và bậc 7, so với tay cầm. (0,0) = không có dây.")]
        public Vector2 stringNear;
        public Vector2 stringFar;
    }

    /// <summary>Một ô vũ khí đang mang: loại, bậc 1..7, nguyên tố khảm.</summary>
    [Serializable]
    public struct WeaponSlot
    {
        public WeaponSO weapon;
        public int tier;
        public SON.Core.ElementType element;
        [Tooltip("Nhân sát thương của bậc.")]
        public float power;
        public float speed;
    }
}
