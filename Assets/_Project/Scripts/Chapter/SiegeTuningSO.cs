using SON.Core;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Số liệu các trận giữ thung lũng (spec §6.3): sức của Đài Hoa Lõi và phần giúp của từng người đã về nhà.</summary>
    [CreateAssetMenu(menuName = "SON/Chapter/Siege Tuning")]
    public class SiegeTuningSO : ScriptableObject
    {
        [Header("Đài Hoa Lõi (thang 100)")]
        [Tooltip("Mỗi con quái còn sống hút chừng này mỗi giây, dù đứng ở đâu.")]
        [Min(0f)] public float drain = 0.35f;
        [Tooltip("Con nào ở gần đài thì hút nhanh hơn.")]
        [Min(0f)] public float drainNear = 1.4f;
        [Min(1f)] public float nearRange = 9f;
        [Tooltip("Dọn xong một đợt thì đài hồi lại chừng này.")]
        [Min(0f)] public float waveHeal = 14f;

        [Header("Kiem: trụ từ làm chậm")]
        [Min(1f)] public float kiemEvery = 9f;
        [Range(0f, 0.9f)] public float kiemSlow = 0.45f;
        [Min(0f)] public float kiemTime = 3.2f;
        [Min(1f)] public float kiemRange = 22f;

        [Header("Mien: phấn hoa hồi máu")]
        [Min(1f)] public float mienEvery = 12f;
        [Range(0f, 1f)] public float mienHeal = 0.12f;

        [Header("Thạch: khiên đá")]
        [Min(1f)] public float thachEvery = 15f;
        [Min(0f)] public float thachShield = 16f;
        [Min(0f)] public float thachTime = 5f;

        [Header("Lưu: sóng đẩy quái khỏi đài")]
        [Min(1f)] public float luuEvery = 11f;
        [Min(1f)] public float luuRange = 14f;
        [Min(0f)] public float luuPush = 7f;
    }
}
