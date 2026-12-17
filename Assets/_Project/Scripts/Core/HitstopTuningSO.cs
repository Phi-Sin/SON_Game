using UnityEngine;

namespace SON.Core
{
    /// <summary>Thời lượng khựng đòn (spec §4.1: 35 ms đòn thường, 85 ms Kích Hệ Phá Giáp).</summary>
    [CreateAssetMenu(menuName = "SON/Game Feel/Hitstop Tuning", fileName = "HitstopTuning")]
    public class HitstopTuningSO : ScriptableObject
    {
        [Tooltip("Đòn thường (giây thực).")]
        [Min(0f)] public float light = 0.035f;
        [Tooltip("Kích Hệ Phá Giáp (giây thực).")]
        [Min(0f)] public float heavy = 0.085f;
    }
}
