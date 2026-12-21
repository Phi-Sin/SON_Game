using SON.Player;
using UnityEngine;

namespace SON.Traversal
{
    /// <summary>
    /// Vùng nước (P3-04, Vùng Thủy): mặt nước là cạnh trên của <see cref="EnvironmentVolume.Area"/>.
    /// SON chưa có Lặn Sâu thì chỉ nổi trên mặt nước; có thì bơi tự do và Lướt Nước 360°.
    /// <see cref="current"/> là dòng chảy xiết đẩy SON khi bơi (lướt nước thì vượt được).
    /// Vùng phụ chỉ có dòng chảy (đường hầm) đặt chồng lên vùng nước chính: mặt nước lấy vùng cao nhất.
    /// </summary>
    public class WaterVolume : EnvironmentVolume
    {
        [Tooltip("Dòng chảy (u/s) đẩy SON khi bơi.")]
        [SerializeField] Vector2 current;

        public Vector2 Current => current;
        public float SurfaceY => area.yMax;

        /// <summary>Đặt vùng nước bằng code (công cụ dựng phòng, test).</summary>
        public void Configure(Rect waterArea, Vector2 flow)
        {
            area = waterArea;
            current = flow;
        }

        protected override void Contribute(Vector2 center, ref EnvironmentSample s)
        {
            s.InWater = true;
            if (area.yMax > s.WaterSurfaceY) s.WaterSurfaceY = area.yMax;
            s.Current += current;
        }

        protected override Color GizmoColor => new Color(0.22f, 0.68f, 0.9f, 0.9f);
    }
}
