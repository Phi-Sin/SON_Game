using SON.Core;
using SON.VFX;
using UnityEngine;

namespace SON.Combat
{
    /// <summary>
    /// Hiệu ứng chung của chiến đấu (pixelfx, tô màu Ngũ Hành): tia trúng đòn theo hệ tấn công, vỡ giáp theo hệ giáp,
    /// chí mạng, trạng thái trên mục tiêu, phản ứng Tương Sinh. Asset: <c>Data/VFX/CombatVfx.asset</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "SON/Combat/Combat VFX")]
    public class CombatVfxSO : ScriptableObject
    {
        public Material spriteMaterial;
        public PixelDigitsSO digits;

        [Tooltip("Theo thứ tự ElementType: Kim, Mộc, Thổ, Thủy, Hỏa.")]
        public VfxClipSO[] hit = new VfxClipSO[5];
        [Tooltip("Kích Hệ Phá Giáp, theo hệ của giáp bị vỡ.")]
        public VfxClipSO[] shatter = new VfxClipSO[5];
        public VfxClipSO crit;

        [Header("Trạng thái")]
        public VfxClipSO burning;
        public VfxClipSO stunned;
        public VfxClipSO rooted;

        [Header("Phản ứng Tương Sinh")]
        public VfxClipSO wildfire;
        public VfxClipSO magmaShield;
        public VfxClipSO tempered;
        public VfxClipSO condense;
        public VfxClipSO bloom;

        [Header("SON (P2-12)")]
        [Tooltip("SON ngã xuống.")]
        public VfxClipSO playerDeath;
        [Tooltip("SON hồi sinh ở Đài Hoa Nhụy.")]
        public VfxClipSO respawn;

        public VfxClipSO Hit(ElementType e) => e == ElementType.None ? null : hit[(int)e - 1];
        public VfxClipSO Shatter(ElementType e) => e == ElementType.None ? crit : shatter[(int)e - 1];
    }
}
