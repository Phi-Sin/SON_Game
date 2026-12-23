using System;

namespace SON.Chapter
{
    /// <summary>Một vật thể trong file bản đồ; mỗi loại chỉ dùng vài trường.</summary>
    [Serializable]
    public class LevelEnt
    {
        public string t, id, kind, text, key, name, to, entry, waves, done, need;
        public float x, y, w, h, dx, dy, time, phase, period, zoom, speed, z, x0, x1;
        public int n, dir, len, order;
        public bool flip, weak, big;
    }

    [Serializable] public class LevelRoom { public string name; public float x, y, w, h; }

    /// <summary>
    /// Bản đồ một khu, xuất từ <c>Tools/son-levels</c>. Ô 2×2 u, <c>rows[0]</c> là hàng dưới cùng.
    /// '#' đất, '.' trống có tường nền, ' ' trống nhìn ra nền xa, '-' bệ mỏng, '^' 'v' gai, '~' dịch độc.
    /// </summary>
    [Serializable]
    public class LevelFile
    {
        public const float Tile = 2f;
        public string name, theme, backdrop, title, music, tint;
        public float ambient = 0.7f;
        public int w, h;
        public string[] rows;
        public LevelRoom[] rooms;
        public LevelEnt[] ents;

        public char At(int x, int y) => x < 0 || y < 0 || x >= w || y >= h ? '#' : rows[y][x];
        public bool Solid(int x, int y) => At(x, y) == '#';
    }
}
