using UnityEngine;

namespace SON.World
{
    /// <summary>Toán khung hình camera phối cảnh nhìn vào mặt phẳng Z = 0 (thuần, test được ở EditMode).</summary>
    public static class CameraFraming
    {
        /// <summary>Nửa kích thước vùng nhìn thấy trên mặt phẳng chơi ở khoảng cách <paramref name="distance"/>.</summary>
        public static Vector2 HalfExtents(float distance, float verticalFov, float aspect)
        {
            float halfH = distance * Mathf.Tan(verticalFov * 0.5f * Mathf.Deg2Rad);
            return new Vector2(halfH * aspect, halfH);
        }

        /// <summary>
        /// Vùng vị trí (x, y) camera được phép đứng để khung hình không lộ ra ngoài phòng.
        /// Phòng nhỏ hơn khung hình theo trục nào thì camera đứng giữa phòng theo trục đó.
        /// </summary>
        public static Rect ConfineRect(Rect room, Vector2 halfView)
        {
            float xMin = room.xMin + halfView.x, xMax = room.xMax - halfView.x;
            float yMin = room.yMin + halfView.y, yMax = room.yMax - halfView.y;
            if (xMin > xMax) xMin = xMax = room.center.x;
            if (yMin > yMax) yMin = yMax = room.center.y;
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        /// <summary>
        /// Số pixel màn hình mà một texel chiếm, với vật cách camera <paramref name="depth"/> (u) và mỗi texel rộng
        /// <paramref name="worldPerTexel"/> (u). Ở mặt chơi Z = 0, 1080p: 1080 / 33.75 / 16 = 2 px/texel.
        /// </summary>
        public static float ScreenPixelsPerTexel(float worldPerTexel, float depth, float verticalFov, float screenHeightPx)
        {
            float viewHeight = 2f * depth * Mathf.Tan(verticalFov * 0.5f * Mathf.Deg2Rad);
            return viewHeight > 0f ? screenHeightPx / viewHeight * worldPerTexel : 0f;
        }

        public static Rect Lerp(Rect a, Rect b, float t) => Rect.MinMaxRect(
            Mathf.Lerp(a.xMin, b.xMin, t), Mathf.Lerp(a.yMin, b.yMin, t),
            Mathf.Lerp(a.xMax, b.xMax, t), Mathf.Lerp(a.yMax, b.yMax, t));
    }
}
