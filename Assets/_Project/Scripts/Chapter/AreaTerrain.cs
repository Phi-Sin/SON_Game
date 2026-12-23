using System;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Dựng lưới địa hình của khu từ file bản đồ lúc nạp scene (cả trong Editor), nên scene rất nhẹ:
    /// tường nền, mặt trên có bề dày, gạch, mép cỏ / kim loại, bệ mỏng, gai. Ánh đèn và độ tối theo chiều sâu nướng vào màu đỉnh.
    /// </summary>
    [ExecuteAlways]
    public class AreaTerrain : MonoBehaviour
    {
        [Serializable] public struct Lamp { public Vector2 position; public float radius; public Color color; }
        [Serializable] public struct Chunk { public int x, y; public MeshFilter back, front; }

        public const int Size = 32;
        [SerializeField] TextAsset level;
        [SerializeField] Chunk[] chunks = Array.Empty<Chunk>();
        [SerializeField] Lamp[] lamps = Array.Empty<Lamp>();
        const float BackZ = 3f, Grid = 8f, Inset = 0.0001f;
        const int Reach = 6;

        LevelFile _file;
        byte[] _depth;
        Color _ambient;
        Vector3[] _v; Vector2[] _uv; Color32[] _c; int[] _tri;
        int _n;

        public void Configure(TextAsset l, Chunk[] c, Lamp[] lights) { level = l; chunks = c; lamps = lights; }

        void OnEnable() => Build();

        void OnDisable()
        {
            foreach (Chunk c in chunks) { Free(c.back); Free(c.front); }
        }

        static void Free(MeshFilter f)
        {
            if (f == null || f.sharedMesh == null) return;
            if (Application.isPlaying) Destroy(f.sharedMesh); else DestroyImmediate(f.sharedMesh);
            f.sharedMesh = null;
        }

        public void Build()
        {
            if (level == null || chunks.Length == 0) return;
            _file = JsonUtility.FromJson<LevelFile>(level.text);
            ColorUtility.TryParseHtmlString(string.IsNullOrEmpty(_file.tint) ? "#ffffff" : _file.tint, out _ambient);
            _ambient *= _file.ambient;
            Distances();
            const int max = 16000;
            _v = new Vector3[max * 4]; _uv = new Vector2[max * 4]; _c = new Color32[max * 4]; _tri = new int[max * 6];
            for (int i = 0; i < max; i++)
            {
                int a = i * 4, b = i * 6;
                _tri[b] = a; _tri[b + 1] = a + 1; _tri[b + 2] = a + 2; _tri[b + 3] = a; _tri[b + 4] = a + 2; _tri[b + 5] = a + 3;
            }
            foreach (Chunk c in chunks)
            {
                Back(c); Upload(c.back);
                Front(c); Upload(c.front);
            }
            _v = null; _uv = null; _c = null; _tri = null; _depth = null;
        }

        /// <summary>Số ô từ mỗi ô đất tới chỗ trống gần nhất (đất càng sâu càng tối).</summary>
        void Distances()
        {
            int w = _file.w, h = _file.h;
            _depth = new byte[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) _depth[y * w + x] = (byte)(_file.Solid(x, y) ? Reach : 0);
            for (int pass = 0; pass < Reach; pass++)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x, d = _depth[i];
                        if (d == 0) continue;
                        if (x > 0) d = Mathf.Min(d, _depth[i - 1] + 1);
                        if (x < w - 1) d = Mathf.Min(d, _depth[i + 1] + 1);
                        if (y > 0) d = Mathf.Min(d, _depth[i - w] + 1);
                        if (y < h - 1) d = Mathf.Min(d, _depth[i + w] + 1);
                        _depth[i] = (byte)d;
                    }
        }

        int Depth(int x, int y) => x < 0 || y < 0 || x >= _file.w || y >= _file.h ? Reach : _depth[y * _file.w + x];

        Color Light(float x, float y)
        {
            Color c = _ambient;
            for (int i = 0; i < lamps.Length; i++)
            {
                ref Lamp l = ref lamps[i];
                float dx = x - l.position.x, dy = y - l.position.y, d = dx * dx + dy * dy;
                if (d >= l.radius * l.radius) continue;
                float k = 1f - Mathf.Sqrt(d) / l.radius;
                k *= k;
                c.r += l.color.r * k; c.g += l.color.g * k; c.b += l.color.b * k;
            }
            return c;
        }

        /// <summary>Độ sáng ở một góc ô đất: lấy ô trống nhất trong bốn ô quanh góc.</summary>
        float Corner(int x, int y)
        {
            int d = Mathf.Min(Mathf.Min(Depth(x, y), Depth(x - 1, y)), Mathf.Min(Depth(x, y - 1), Depth(x - 1, y - 1)));
            return d <= 1 ? 1f : d == 2 ? 0.74f : d == 3 ? 0.48f : d == 4 ? 0.28f : d == 5 ? 0.15f : 0.08f;
        }

        void Quad(float x, float y, float w, float h, float z0, float z1, int col, int row, float k0, float k1, float k2, float k3, bool flipV = false, float vh = 1f)
        {
            if (_n * 4 + 4 > _v.Length) return;
            int i = _n++ * 4;
            _v[i] = new Vector3(x, y, z0); _v[i + 1] = new Vector3(x, y + h, z1); _v[i + 2] = new Vector3(x + w, y + h, z1); _v[i + 3] = new Vector3(x + w, y, z0);
            float u0 = col / Grid + Inset, u1 = (col + 1) / Grid - Inset, v1 = 1f - row / Grid - Inset, v0 = 1f - (row + vh) / Grid + Inset;
            if (flipV) { float t = v0; v0 = v1; v1 = t; }
            _uv[i] = new Vector2(u0, v0); _uv[i + 1] = new Vector2(u0, v1); _uv[i + 2] = new Vector2(u1, v1); _uv[i + 3] = new Vector2(u1, v0);
            _c[i] = Shade(x, y, k0); _c[i + 1] = Shade(x, y + h, k1); _c[i + 2] = Shade(x + w, y + h, k2); _c[i + 3] = Shade(x + w, y, k3);
        }

        Color32 Shade(float x, float y, float k)
        {
            Color c = Light(x, y);
            return new Color32((byte)(Mathf.Clamp01(c.r * k) * 255f), (byte)(Mathf.Clamp01(c.g * k) * 255f), (byte)(Mathf.Clamp01(c.b * k) * 255f), 255);
        }

        const float WallShade = 0.76f, Trim = 0.62f;
        bool Open(int x, int y) => !_file.Solid(x, y) && !Backed(x, y);
        bool Wall(int x, int y) { char c = _file.At(x, y); return c != '#' && c != ' '; }
        /// <summary>Bệ mỏng, gai, độc: có tường nền hay không thì theo ô bên cạnh.</summary>
        bool Backed(int x, int y)
        {
            char c = _file.At(x, y);
            if (c == '.') return true;
            if (c == ' ') return false;
            for (int r = 1; r < 9; r++)
            {
                char a = _file.At(x, y + r);
                if (a == '.') return true;
                if (a == ' ') return false;
                if (a == '#') break;
            }
            for (int r = 1; r < 9; r++)
            {
                char a = _file.At(x - r, y), b = _file.At(x + r, y);
                if (a == '.' || b == '.') return true;
                if (a == ' ' || b == ' ') return false;
            }
            return true;
        }

        void Back(Chunk c)
        {
            _n = 0;
            const float T = LevelFile.Tile;
            for (int y = c.y; y < Mathf.Min(_file.h, c.y + Size); y++)
                for (int x = c.x; x < Mathf.Min(_file.w, c.x + Size); x++)
                {
                    bool solid = _file.Solid(x, y);
                    // tường nền lấn một ô vào sau khối đất để không hở mép khi nhìn chéo
                    bool wall = solid
                        ? (Wall(x - 1, y) && Backed(x - 1, y)) || (Wall(x + 1, y) && Backed(x + 1, y)) || (Wall(x, y - 1) && Backed(x, y - 1)) || (Wall(x, y + 1) && Backed(x, y + 1))
                        : Backed(x, y);
                    if (!wall) continue;
                    Quad(x * T, y * T, T, T, BackZ, BackZ, x & 3, 4 + (3 - (y & 3)), Near(x, y), Near(x, y + 1), Near(x + 1, y + 1), Near(x + 1, y));
                    if (solid) continue;
                    // viền gờ quanh cửa sổ và chỗ tường vỡ
                    int v = (x * 7 + y * 3) & 3;
                    if (Open(x - 1, y)) Quad(x * T, y * T, T, T, BackZ, BackZ, 4 + v, 2, Trim, Trim, Trim, Trim);
                    if (Open(x + 1, y)) Quad(x * T, y * T, T, T, BackZ, BackZ, 4 + v, 3, Trim, Trim, Trim, Trim);
                    if (Open(x, y - 1)) Quad(x * T, y * T, T, T, BackZ, BackZ, 4 + (x & 3), 1, Trim, Trim, Trim, Trim);
                    if (Open(x, y + 1)) Quad(x * T, y * T, T, T, BackZ, BackZ, 4 + (x & 3), 0, Trim, Trim, Trim, Trim);
                }
            for (int y = c.y; y < Mathf.Min(_file.h, c.y + Size); y++)
                for (int x = c.x; x < Mathf.Min(_file.w, c.x + Size); x++)
                    if (_file.Solid(x, y) && !_file.Solid(x, y + 1)) // mặt sàn nằm ngang, lùi vào trong
                        Quad(x * T, (y + 1) * T, T, 0f, 0f, BackZ, 4 + (x & 3), 5, 0.95f, 0.5f, 0.5f, 0.95f);
        }

        /// <summary>Tường nền tối dần ở sát góc với khối đất (bóng tiếp xúc).</summary>
        float Near(int x, int y)
        {
            int n = 0;
            if (_file.Solid(x, y)) n++;
            if (_file.Solid(x - 1, y)) n++;
            if (_file.Solid(x, y - 1)) n++;
            if (_file.Solid(x - 1, y - 1)) n++;
            return WallShade * (n == 0 ? 1f : n == 1 ? 0.8f : 0.62f);
        }

        void Front(Chunk c)
        {
            _n = 0;
            const float T = LevelFile.Tile;
            int x1 = Mathf.Min(_file.w, c.x + Size), y1 = Mathf.Min(_file.h, c.y + Size);
            for (int y = c.y; y < y1; y++)
                for (int x = c.x; x < x1; x++)
                {
                    if (!_file.Solid(x, y)) continue;
                    Quad(x * T, y * T, T, T, 0f, 0f, x & 3, 3 - (y & 3), Corner(x, y), Corner(x, y + 1), Corner(x + 1, y + 1), Corner(x + 1, y));
                }
            for (int y = c.y; y < y1; y++)
                for (int x = c.x; x < x1; x++)
                {
                    char t = _file.At(x, y);
                    int v = (x * 7 + y * 3) & 3;
                    float px = x * T, py = y * T;
                    if (t == '#')
                    {
                        if (!_file.Solid(x, y - 1)) Quad(px, py, T, T, 0f, 0f, 4 + (x & 3), 1, 0.8f, 0.9f, 0.9f, 0.8f);
                        if (!_file.Solid(x - 1, y)) Quad(px, py, T, T, 0f, 0f, 4 + v, 2, 1f, 1f, 1f, 1f);
                        if (!_file.Solid(x + 1, y)) Quad(px, py, T, T, 0f, 0f, 4 + v, 3, 1f, 1f, 1f, 1f);
                        if (!_file.Solid(x, y + 1)) Quad(px, py, T, T, 0f, 0f, 4 + (x & 3), 0, 1.1f, 1.15f, 1.15f, 1.1f);
                    }
                    else if (t == '-')
                    {
                        bool l = _file.At(x - 1, y) == '-', r = _file.At(x + 1, y) == '-';
                        Quad(px, py, T, T, 0f, 0f, !l ? 4 : !r ? 7 : 5 + (x & 1), 4, 1.05f, 1.1f, 1.1f, 1.05f);
                    }
                    else if (t == '^') Quad(px, py, T, T, 0f, 0f, 4 + v, 6, 1f, 1.15f, 1.15f, 1f);
                    else if (t == 'v') Quad(px, py, T, T, 0f, 0f, 4 + v, 6, 1.15f, 1f, 1f, 1.15f, true);
                }
        }

        void Upload(MeshFilter f)
        {
            if (f == null) return;
            Free(f);
            if (_n == 0) return;
            var m = new Mesh { name = f.name, hideFlags = HideFlags.HideAndDontSave };
            m.SetVertices(_v, 0, _n * 4);
            m.SetUVs(0, _uv, 0, _n * 4);
            m.SetColors(_c, 0, _n * 4);
            m.SetTriangles(_tri, 0, _n * 6, 0);
            m.RecalculateBounds();
            f.sharedMesh = m;
        }
    }
}
