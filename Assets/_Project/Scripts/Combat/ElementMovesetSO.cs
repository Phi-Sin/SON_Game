using System;
using SON.Core;
using SON.VFX;
using UnityEngine;

namespace SON.Combat
{
    /// <summary>Một nhịp của combo thường 3 nhịp (spec §5.4).</summary>
    [Serializable]
    public struct ComboStep
    {
        [Tooltip("Hệ số nhân với sát thương gốc (CombatTuning.basicDamage).")]
        public float damage;
        [Tooltip("Vùng trúng: dài về phía trước × cao (u), tính từ mép thân SON.")]
        public Vector2 reach;
        [Tooltip("Thời gian khóa trước khi đánh nhịp kế (giây).")]
        public float lockout;
        [Tooltip("Đẩy lùi mục tiêu (u).")]
        public float knockback;
        [Tooltip("Để lại tàn lửa: thiêu đốt bấy nhiêu giây (CombatTuning.emberDps).")]
        public float embers;
        public VfxClipSO vfx;
        [Tooltip("Độ lệch gốc hiệu ứng so với chân SON (x theo hướng mặt).")]
        public Vector2 vfxOffset;
        [Tooltip("Nhịp này bắn đạn thay vì chém tại chỗ.")]
        public bool projectile;
        public ProjectileSpec shot;
    }

    /// <summary>Đạn của đòn thường / kỹ năng (giọt áp lực Thủy, Cầu Dung Nham Hỏa).</summary>
    [Serializable]
    public struct ProjectileSpec
    {
        public float speed;
        public float range;
        [Tooltip("Bán kính va chạm (u).")]
        public float radius;
        [Tooltip("Nổ lan khi chạm (u); 0 = chỉ trúng một mục tiêu.")]
        public float blastRadius;
        [Tooltip("Độ cao nòng so với chân SON (u).")]
        public float muzzleHeight;
        [Tooltip("Hình viên đạn rời nòng cao hơn đường bay thật bao nhiêu (u) rồi hạ dần về: nòng súng ngang vai mà vẫn trúng quái thấp.")]
        public float visualLift;
        public VfxClipSO flight;
        public VfxClipSO impact;
        [Tooltip("Hình riêng của viên đạn: khung 0 = thân, khung cuối = phần nguyên tố (nhuộm màu). Trống = chỉ có hiệu ứng bay.")]
        public VfxClipSO sprite;
        [Tooltip("Tự xoay khi bay (độ/giây).")]
        public float spin;
        [Tooltip("Xuyên qua mọi mục tiêu trên đường.")]
        public bool pierce;
        [Tooltip("Choáng / trói mục tiêu trúng (giây), chỉ với đạn kỹ năng.")]
        public float stun;
        public float root;
    }

    /// <summary>
    /// Kỹ năng Nguyên Tố hoặc Tuyệt kỹ Lõi. Trường dùng chung, mỗi hệ đọc theo cách riêng (xem PlayerCombat.Cast*):
    /// damage × basicDamage, armorScale nhân riêng phần trừ giáp (kỹ năng "phá giáp nhanh nhất"), range / radius / height
    /// là vùng, hits × interval là số nhát, delay là lúc trúng, duration / status / percent là thời lượng hoặc tỉ lệ phụ.
    /// </summary>
    [Serializable]
    public struct AbilitySpec
    {
        public string displayName;
        [Tooltip("Spirit (kỹ năng) hoặc % Nộ Hoa (tuyệt kỹ, luôn 100).")]
        public float cost;
        public float cooldown;
        public float damage;
        public float armorScale;
        public float range;
        public float radius;
        public float height;
        public int hits;
        public float interval;
        public float delay;
        public float duration;
        [Tooltip("Thời lượng hiệu ứng phụ lên mục tiêu (trói, choáng...).")]
        public float status;
        [Tooltip("Tỉ lệ phụ: % lá chắn, % hồi máu...")]
        public float percent;
        [Tooltip("Đẩy lùi (u).")]
        public float knockback;
        [Tooltip("Thiêu đốt mỗi giây, kéo dài status giây.")]
        public float burn;
        public VfxClipSO vfx;
        public VfxClipSO vfxExtra;
        public Vector2 vfxOffset;
        public ProjectileSpec shot;
    }

    /// <summary>
    /// Bộ chiêu của một hệ (spec §5.4): combo thường 3 nhịp, Kỹ năng Nguyên Tố (K / Y, tiêu Spirit), Tuyệt kỹ Lõi (U / RT, tiêu 100% Nộ Hoa).
    /// Asset: <c>Data/Elements/Movesets/Moveset_&lt;Hệ&gt;.asset</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "SON/Combat/Element Moveset")]
    public class ElementMovesetSO : ScriptableObject
    {
        public ElementType element;
        public string style;
        public ComboStep[] combo = new ComboStep[3];
        public AbilitySpec skill;
        public AbilitySpec ultimate;
    }
}
