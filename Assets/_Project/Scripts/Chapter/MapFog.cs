using System;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Phần đã đi qua của một khu, mỗi bit một ô sương mù; nằm trong save.</summary>
    [Serializable]
    public class AreaFog
    {
        public string area;
        public int[] bits = Array.Empty<int>();
    }

    /// <summary>Mở sương mù bản đồ quanh SON. Ô sương 8×6 ô đất, nên một khu tốn chưa tới trăm byte trong save.</summary>
    public static class MapFog
    {
        public const int CellW = 8, CellH = 6;
        static AreaFog s_fog;
        static MapArea s_area;
        static int s_last = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Forget() { s_fog = null; s_area = null; s_last = -1; }

        public static int Columns(MapArea a) => (a.w + CellW - 1) / CellW;
        public static int Rows(MapArea a) => (a.h + CellH - 1) / CellH;

        public static AreaFog Of(string area)
        {
            var all = WorldState.Data.fog;
            for (int i = 0; i < all.Count; i++) if (all[i].area == area) return all[i];
            return null;
        }

        /// <summary>Vào khu mới: lấy (hoặc tạo) sương của khu đó.</summary>
        public static void Enter(string area)
        {
            Forget();
            WorldMapSO map = ChapterContentSO.Current.map;
            s_area = map != null ? map.Find(area) : null;
            if (s_area == null) return;
            int need = (Columns(s_area) * Rows(s_area) + 31) / 32;
            s_fog = Of(area);
            if (s_fog == null) { s_fog = new AreaFog { area = area }; WorldState.Data.fog.Add(s_fog); }
            if (s_fog.bits == null || s_fog.bits.Length != need) s_fog.bits = new int[need];
        }

        /// <summary>Gọi mỗi khung khi đang chơi; chỉ làm việc khi SON sang ô sương khác.</summary>
        public static void Walk(Vector2 at)
        {
            if (s_fog == null) return;
            int cols = Columns(s_area), rows = Rows(s_area);
            int cx = Mathf.Clamp((int)(at.x / (LevelFile.Tile * CellW)), 0, cols - 1), cy = Mathf.Clamp((int)(at.y / (LevelFile.Tile * CellH)), 0, rows - 1);
            int here = cy * cols + cx;
            if (here == s_last) return;
            s_last = here;
            for (int y = Mathf.Max(0, cy - 1); y <= Mathf.Min(rows - 1, cy + 1); y++)
                for (int x = Mathf.Max(0, cx - 1); x <= Mathf.Min(cols - 1, cx + 1); x++) { int i = y * cols + x; s_fog.bits[i >> 5] |= 1 << (i & 31); }
        }

        /// <summary>Ô đất (tx, ty) đã nằm trong vùng từng đi qua chưa.</summary>
        public static bool Seen(MapArea a, AreaFog f, int tx, int ty)
        {
            if (f == null) return false;
            int i = ty / CellH * Columns(a) + tx / CellW;
            return i >> 5 < f.bits.Length && (f.bits[i >> 5] & (1 << (i & 31))) != 0;
        }

        /// <summary>Phần khu đã khám phá, 0..1.</summary>
        public static float Share(MapArea a, AreaFog f)
        {
            if (f == null) return 0f;
            int n = Columns(a) * Rows(a), open = 0, all = 0;
            for (int i = 0; i < n; i++)
            {
                // ô toàn đất đá thì không ai tới được, không tính
                if (!Hollow(a, i % Columns(a), i / Columns(a))) continue;
                all++;
                if (i >> 5 < f.bits.Length && (f.bits[i >> 5] & (1 << (i & 31))) != 0) open++;
            }
            return all == 0 ? 0f : open / (float)all;
        }

        /// <summary>Có mặt sàn đứng được trong ô sương này.</summary>
        static bool Hollow(MapArea a, int cx, int cy)
        {
            for (int y = Mathf.Max(1, cy * CellH); y < Mathf.Min(a.h, (cy + 1) * CellH); y++)
                for (int x = cx * CellW; x < Mathf.Min(a.w, (cx + 1) * CellW); x++)
                    if (!a.Solid(x, y) && a.Solid(x, y - 1)) return true;
            return false;
        }
    }
}
