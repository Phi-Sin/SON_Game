using SON.VFX;
using UnityEngine;

namespace SON.Progression
{
    /// <summary>Nhóm nguyên liệu, để xếp trong túi và chọn cách khai thác.</summary>
    public enum ResourceKind { Monster, Trophy, Plant, Stone, Metal, Aquatic, Hide }

    /// <summary>
    /// Một loại tài nguyên chế tạo tuyến tính (spec §6.1–6.2), ví dụ Quặng Bạc Rèn của Vùng Kim.
    /// Quái nhỏ có 10% rơi món riêng của loài; cây, đá, thú có số lượng cố định mỗi lần vào game. Asset: <c>Data/Resources</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "SON/Progression/Resource")]
    public class ResourceSO : ScriptableObject
    {
        [Tooltip("Khóa ổn định cho save (vd. kim_ore).")]
        public string id = "resource";
        public string displayName = "Tài nguyên";
        public ResourceKind kind = ResourceKind.Metal;
        [Tooltip("Biểu tượng trong túi, trong bảng chế tạo và lúc nằm trên đất.")]
        public Sprite icon;
        [Tooltip("Tìm ở đâu: hiện trong bảng chế tạo khi còn thiếu.")]
        public string source = "";
        public Color color = Color.white;
        [Tooltip("Hình lặp khi nằm trên đất (pixelfx).")]
        public VfxClipSO idle;
        [Tooltip("Nhuộm màu hiệu ứng idle (dùng chung một clip cho nhiều loại tài nguyên).")]
        public Color idleTint = Color.white;
        [Tooltip("Hiệu ứng lúc nhặt.")]
        public VfxClipSO collect;
    }
}
