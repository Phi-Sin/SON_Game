using SON.VFX;
using UnityEngine;

namespace SON.Progression
{
    /// <summary>
    /// Một loại tài nguyên chế tạo tuyến tính (spec §6.1–6.2), ví dụ Quặng Bạc Rèn của Vùng Kim.
    /// Quái rơi số lượng cố định (không RNG). Asset: <c>Data/Resources/Resource_*.asset</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "SON/Progression/Resource")]
    public class ResourceSO : ScriptableObject
    {
        [Tooltip("Khóa ổn định cho save (vd. kim_ore).")]
        public string id = "resource";
        public string displayName = "Tài nguyên";
        public Color color = Color.white;
        [Tooltip("Hình lặp khi nằm trên đất (pixelfx).")]
        public VfxClipSO idle;
        [Tooltip("Nhuộm màu hiệu ứng idle (dùng chung một clip cho nhiều loại tài nguyên).")]
        public Color idleTint = Color.white;
        [Tooltip("Hiệu ứng lúc nhặt.")]
        public VfxClipSO collect;
    }
}
