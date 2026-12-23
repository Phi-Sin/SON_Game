using System;
using System.Collections.Generic;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Trồng cây cỏ, dây leo, bệ mỏng, gai, khối tiền cảnh lên địa hình lúc nạp khu: vị trí suy ra từ bản đồ theo số ngẫu nhiên cố định
    /// nên lần nào cũng như nhau, scene không phải chứa hàng nghìn vật. Mọi hình của một lớp trong một ô lưới gộp thành một lưới tam giác.
    /// Shader SON/Flora lo gió và cỏ rạp theo SON.
    /// </summary>
    [ExecuteAlways]
    public class AreaDecor : MonoBehaviour
    {
        [Serializable] class AtlasItem { public string n = ""; public int x, y, w, h, ox, oy; }
        [Serializable] class AtlasFile { public int w = 1, h = 1; public AtlasItem[] items = Array.Empty<AtlasItem>(); }

        /// <summary>Lớp vẽ, từ xa tới gần. Mỗi lớp có vật liệu, độ sâu và thứ tự vẽ riêng.</summary>
        public enum Layer { Far, Back, Behind, Edge, Front, Fore }
        [Serializable] public struct LayerStyle { public Material material; public float z; public int order; }

        [SerializeField] TextAsset level, atlas;
        [Tooltip("Theo thứ tự của Layer.")]
        [SerializeField] LayerStyle[] layers = Array.Empty<LayerStyle>();
        [SerializeField] Transform common, barren, restored;
        [Header("Mật độ")]
        [SerializeField, Range(0f, 1f)] float grass = 0.8f;
        [SerializeField, Range(0f, 1f)] float bush = 0.15f;
        [SerializeField, Range(0f, 1f)] float hang = 0.3f;
        [SerializeField, Range(0f, 1f)] float trees = 0f;
        [SerializeField, Range(0f, 1f)] float fore = 0.5f;

        const float T = LevelFile.Tile, Ppu = 32f, Cell = 64f;
        LevelFile _l;
        AtlasFile _a;
        Dictionary<string, List<AtlasItem>> _groups;
        Dictionary<long, Batch> _batches;
        readonly List<GameObject> _made = new List<GameObject>();
        List<Vector2> _keep;

        class Batch
        {
            public readonly List<Vector3> v = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<Vector4> piv = new List<Vector4>(); public readonly List<Color32> c = new List<Color32>(); public readonly List<int> t = new List<int>();
            public Layer layer; public Transform parent;
        }

        public void Configure(TextAsset l, TextAsset a, LayerStyle[] s, Transform c, Transform b, Transform r, float gr, float bu, float ha, float tr, float fo)
        {
            level = l; atlas = a; layers = s; common = c; barren = b; restored = r; grass = gr; bush = bu; hang = ha; trees = tr; fore = fo;
        }

        void OnEnable() => Build();

        void OnDisable()
        {
            foreach (GameObject g in _made)
            {
                if (g == null) continue;
                Mesh m = g.GetComponent<MeshFilter>().sharedMesh;
                if (Application.isPlaying) { Destroy(m); Destroy(g); } else { DestroyImmediate(m); DestroyImmediate(g); }
            }
            _made.Clear();
        }

        static float H(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 974634757); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xffffff) / 16777216f; } }

        public void Build()
        {
            if (level == null || atlas == null || layers.Length < 6) return;
            OnDisable();
            _l = JsonUtility.FromJson<LevelFile>(level.text);
            _a = JsonUtility.FromJson<AtlasFile>(atlas.text);
            _groups = new Dictionary<string, List<AtlasItem>>();
            _batches = new Dictionary<long, Batch>();
            foreach (AtlasItem i in _a.items)
            {
                string g = i.n.Substring(0, i.n.LastIndexOf('_'));
                if (!_groups.TryGetValue(g, out var list)) _groups[g] = list = new List<AtlasItem>();
                list.Add(i);
            }
            // chỗ có việc để làm thì tiền cảnh tránh ra
            _keep = new List<Vector2>();
            foreach (LevelEnt e in _l.ents) if (e.t != "prop" && e.t != "lamp" && e.t != "hang" && e.t != "tree" && e.t != "ore") _keep.Add(new Vector2(e.x, e.y));
            Floors(); Ceilings(); Platforms(); Spikes();
            foreach (Batch b in _batches.Values) Upload(b);
            _groups = null; _batches = null; _l = null; _a = null; _keep = null;
        }

        bool Air(int x, int y) { char c = _l.At(x, y); return c == '.' || c == ' ' || c == '-'; }
        bool Clear(float x, float y, float r) { foreach (Vector2 k in _keep) if (Mathf.Abs(k.x - x) < r && Mathf.Abs(k.y - y) < 14f) return false; return true; }
        AtlasItem Pick(string g, float k) => _groups.TryGetValue(g, out var l) ? l[Mathf.Min(l.Count - 1, (int)(k * l.Count))] : null;

        static Color Grey(float k) => new Color(k, k, k);

        void Floors()
        {
            for (int y = 1; y < _l.h - 1; y++)
                for (int x = 1; x < _l.w - 1; x++)
                {
                    if (!_l.Solid(x, y - 1) || !Air(x, y)) continue;
                    float py = y * T - 0.22f;
                    int room = 1;
                    while (room < 14 && Air(x, y + room)) room++;
                    bool open = _l.At(x, y) == ' ' || _l.At(x, Mathf.Min(_l.h - 1, y + 4)) == ' ';
                    float g = grass * (open ? 1f : 0.62f);
                    for (int s = 0; s < 2; s++)
                    {
                        Transform p = s == 0 ? barren : restored; string f = s == 0 ? "B" : "R"; float k = s == 0 ? g * 0.75f : Mathf.Min(1f, g * 1.35f);
                        for (int i = 0; i < 3; i++)
                        {
                            int h = i * 11 + s * 101;
                            float px = (x + (i + H(x, y, h)) / 3f) * T;
                            // cỏ mọc thành đám: chỗ dày chỗ thưa
                            float clump = Mathf.PerlinNoise(px * 0.13f + s * 40f, y * 3.7f);
                            if (H(x, y, h + 1) < k * Mathf.Clamp01(clump * 2.1f - 0.25f)) Put(p, Layer.Behind, Pick("grass" + f, H(x, y, h + 2)), px, py, 0.75f + 0.55f * H(x, y, h + 3), H(x, y, h + 4) < 0.5f, Grey(0.82f + 0.18f * H(x, y, h + 5)), 0.62f);
                            if (i < 2 && H(x, y, h + 6) < k * 0.55f * Mathf.Clamp01(clump * 2f - 0.3f)) Put(p, Layer.Front, Pick("grass" + f, H(x, y, h + 7)), px + 0.5f, py + 0.2f, 0.5f + 0.35f * H(x, y, h + 8), H(x, y, h + 9) < 0.5f, Grey(1f), 0.7f);
                            if (i < 2 && H(x, y, h + 10) < k * 0.7f) Put(p, Layer.Back, Pick("grass" + f, H(x, y, h + 12)), px, y * T - 0.3f, 1.2f + 0.8f * H(x, y, h + 13), H(x, y, h + 14) < 0.5f, Grey(0.8f), 0.6f);
                        }
                        int q = 300 + s * 50; float cx = (x + H(x, y, q)) * T;
                        if (H(x, y, q + 1) < bush * (open ? 1f : 0.5f)) Put(p, Layer.Behind, Pick("fern" + f, H(x, y, q + 2)), cx, py, 0.7f + 0.5f * H(x, y, q + 3), H(x, y, q + 4) < 0.5f, Color.white, 0.5f);
                        if (H(x, y, q + 5) < bush * 1.3f) Put(p, Layer.Back, Pick("bush" + f, H(x, y, q + 6)), cx, y * T - 0.35f, 0.9f + 0.8f * H(x, y, q + 7), H(x, y, q + 8) < 0.5f, Grey(0.86f), 0.26f);
                        if (s == 1 && H(x, y, q + 9) < bush * 1.6f) Put(p, Layer.Behind, Pick("flowerR", H(x, y, q + 10)), cx + 0.7f, py, 0.75f + 0.5f * H(x, y, q + 11), H(x, y, q + 12) < 0.5f, Color.white, 0.6f);
                        // cỏ rủ qua mép vực
                        for (int side = -1; side <= 1; side += 2)
                            if (Air(x + side, y - 1) && Air(x + side, y) && H(x, y, q + 14 + side) < 0.75f)
                            {
                                float ex = (side < 0 ? x : x + 1) * T;
                                Put(p, Layer.Edge, Pick("moss" + f, H(x, y, q + 17 + side)), ex - side * 0.5f, y * T - 0.05f, 0.9f, side < 0, Grey(0.95f), 0.4f);
                                if (H(x, y, q + 20 + side) < 0.5f) Put(p, Layer.Edge, Pick("vine" + f, H(x, y, q + 23 + side) * 0.75f), ex - side * 0.12f, y * T - 0.05f, 0.8f, side < 0, Grey(0.92f), 0.35f);
                            }
                        if (trees > 0f && open && room >= 9)
                        {
                            float th = H(x, y, q + 30);
                            if (th < trees * 0.11f) Put(p, Layer.Back, Pick("tree" + f, H(x, y, q + 31)), cx, y * T - 0.5f, 0.85f + 0.35f * H(x, y, q + 32), H(x, y, q + 33) < 0.5f, Grey(0.9f), 0.05f);
                            else if (th < trees * 0.27f) Put(p, Layer.Far, Pick("tree" + f, H(x, y, q + 34)), cx, y * T - 0.6f, 0.9f + 0.6f * H(x, y, q + 35), H(x, y, q + 36) < 0.5f, Grey(0.92f), 0.05f);
                        }
                    }
                    if (H(x, y, 400) < 0.1f) Put(common, Layer.Behind, Pick("rock", H(x, y, 401) * 0.75f), (x + H(x, y, 402)) * T, py - 0.1f, 0.6f + 0.6f * H(x, y, 403), H(x, y, 404) < 0.5f, Grey(0.9f), 0f);
                    if (H(x, y, 405) < 0.1f) Put(common, Layer.Back, Pick("rock", 0.4f + H(x, y, 406) * 0.6f), (x + H(x, y, 407)) * T, y * T - 0.6f, 1f + H(x, y, 408), H(x, y, 409) < 0.5f, Grey(0.85f), 0f);
                    // tiền cảnh: chỉ nhô ngọn lên khỏi mép đất
                    float fx = (x + 0.5f) * T;
                    if (_l.Solid(x, y - 3) && H(x / 9, y, 420) < fore && x % 9 == (int)(H(x / 9, y, 421) * 8.99f) && Clear(fx, y * T, 9f))
                    {
                        AtlasItem it = Pick("foreUp", H(x, y, 422));
                        if (it != null) { float s = Mathf.Max(0.8f, 8.5f * Ppu / it.h) * (1f + 0.2f * H(x, y, 423)); Put(common, Layer.Fore, it, fx, y * T + 0.4f + H(x, y, 424) * 1.6f - it.h / Ppu * s, s, H(x, y, 425) < 0.5f, Color.white, 0.12f); }
                    }
                }
        }

        void Ceilings()
        {
            for (int y = 1; y < _l.h - 1; y++)
                for (int x = 1; x < _l.w - 1; x++)
                {
                    if (!_l.Solid(x, y) || !Air(x, y - 1)) continue;
                    int room = 1;
                    while (room < 20 && Air(x, y - 1 - room)) room++;
                    float py = y * T + 0.12f, free = room * T - 4.6f;
                    for (int s = 0; s < 2; s++)
                    {
                        Transform p = s == 0 ? barren : restored; string f = s == 0 ? "B" : "R"; int q = 500 + s * 40; float k = hang * (s == 0 ? 0.8f : 1.35f);
                        if (H(x, y, q) < k * 1.5f) Put(p, Layer.Edge, Pick("moss" + f, H(x, y, q + 1)), (x + H(x, y, q + 2)) * T, py - 0.02f, 0.7f + 0.6f * H(x, y, q + 3), H(x, y, q + 4) < 0.5f, Grey(0.85f), 0.35f);
                        if (H(x, y, q + 5) < k * 0.8f) Hang(p, Layer.Behind, "vine" + f, x, y, q + 6, free, 1f, 0.4f, 1f);
                        if (H(x, y, q + 15) < k) Hang(p, Layer.Back, "vine" + f, x, y, q + 16, free + 2f, 1.3f, 0.35f, 0.85f);
                    }
                    if (H(x, y, 600) < hang * 0.3f) Hang(common, Layer.Behind, "hang", x, y, 601, free, 1f, 0.16f, 0.95f);
                    if (H(x, y, 610) < hang * 0.45f) Hang(common, Layer.Back, "hang", x, y, 611, free + 2f, 1.35f, 0.12f, 0.8f);
                    float fx = (x + 0.5f) * T;
                    if (room >= 7 && _l.Solid(x, y + 3) && H(x / 8, y, 620) < fore && x % 8 == (int)(H(x / 8, y, 621) * 7.99f) && Clear(fx, (y - room) * T, 8f))
                    {
                        AtlasItem it = Pick("foreDown", H(x, y, 622));
                        if (it != null) { float len = Mathf.Min(it.h / Ppu, room * T * 0.5f + 1.5f); Put(common, Layer.Fore, it, fx, y * T - len + it.h / Ppu * 1f, 1f, H(x, y, 623) < 0.5f, Color.white, 0.14f); }
                    }
                }
        }

        void Hang(Transform p, Layer l, string g, int x, int y, int seed, float free, float scale, float soft, float grey)
        {
            AtlasItem i = Pick(g, H(x, y, seed));
            if (i == null) return;
            float s = scale * (0.8f + 0.4f * H(x, y, seed + 1)), len = i.h / Ppu * s;
            if (len > free) { i = Pick(g, 0f); len = i.h / Ppu * s; if (len > free) return; }
            Put(p, l, i, (x + H(x, y, seed + 2)) * T, y * T + 0.35f, s, H(x, y, seed + 3) < 0.5f, Grey(grey), soft);
        }

        void Platforms()
        {
            for (int y = 0; y < _l.h; y++)
                for (int x = 0; x < _l.w; x++)
                {
                    if (_l.At(x, y) != '-') continue;
                    int n = 1;
                    while (_l.At(x + n, y) == '-') n++;
                    float top = (y + 1) * T;
                    for (int i = 0; i < n; i++)
                    {
                        string g = n > 1 && i == 0 ? "platL" : n > 1 && i == n - 1 ? "platR" : "platM";
                        Put(common, Layer.Edge, Pick(g, H(x + i, y, 700)), (x + i) * T, top, 1f, false, Color.white, 0f, true);
                        for (int s = 0; s < 2; s++)
                        {
                            Transform p = s == 0 ? barren : restored; string f = s == 0 ? "B" : "R"; int q = 710 + s * 30; float gx = (x + i + 0.15f + 0.7f * H(x + i, y, q)) * T;
                            if (H(x + i, y, q + 1) < grass * (s == 0 ? 0.4f : 0.85f)) Put(p, Layer.Behind, Pick("grass" + f, H(x + i, y, q + 2)), gx, top - 0.15f, 0.6f, H(x + i, y, q + 3) < 0.5f, Grey(0.9f), 0.65f);
                            if (H(x + i, y, q + 4) < hang * (s == 0 ? 0.7f : 1.3f)) Put(p, Layer.Edge, Pick("vine" + f, H(x + i, y, q + 5) * 0.55f), gx, top - 0.5f, 0.7f, H(x + i, y, q + 6) < 0.5f, Grey(0.9f), 0.4f);
                        }
                    }
                    x += n;
                }
        }

        void Spikes()
        {
            for (int y = 0; y < _l.h; y++)
                for (int x = 0; x < _l.w; x++)
                {
                    char c = _l.At(x, y);
                    if (c != '^' && c != 'v') continue;
                    AtlasItem i = Pick("spike", H(x, y, 800));
                    if (i == null) continue;
                    if (c == '^') Put(common, Layer.Edge, i, (x + 0.5f) * T, y * T - 0.25f, 0.92f, H(x, y, 801) < 0.5f, Color.white, 0f);
                    else Put(common, Layer.Edge, i, (x + 0.5f) * T, (y + 1) * T + 0.25f, 0.92f, H(x, y, 801) < 0.5f, Color.white, 0f, false, true);
                }
        }

        /// <summary>Thêm một hình với mốc bám đặt tại (x, y). soft 0..1: độ mềm trước gió; vật treo uốn từ trên xuống.</summary>
        void Put(Transform parent, Layer layer, AtlasItem i, float x, float y, float scale, bool flip, Color tint, float soft, bool follow = false, bool upside = false)
        {
            if (i == null) return;
            int cx = Mathf.FloorToInt(x / Cell), cy = Mathf.FloorToInt(y / Cell);
            long key = ((long)(cx + 64) << 24) | ((long)(cy + 64) << 12) | ((long)layer << 4) | (parent == common ? 0L : parent == barren ? 1L : 2L);
            if (!_batches.TryGetValue(key, out Batch b)) _batches[key] = b = new Batch { layer = layer, parent = parent };
            float s = scale / Ppu, up = (i.h - i.oy) * s, down = i.oy * s;
            float x0 = (flip ? i.ox - i.w : -i.ox) * s, x1 = (flip ? i.ox : i.w - i.ox) * s;
            float y0 = -down, y1 = up;
            if (upside) { y0 = -up; y1 = down; }
            float z = layers[(int)layer].z, u0 = (i.x - 0.5f) / _a.w, u1 = (i.x + i.w + 0.5f) / _a.w, v1 = 1f - (i.y - 0.5f) / _a.h, v0 = 1f - (i.y + i.h + 0.5f) / _a.h;
            if (flip) (u0, u1) = (u1, u0);
            if (upside) (v0, v1) = (v1, v0);
            bool hangs = !upside && down > up;
            float height = hangs ? -down : Mathf.Max(0.1f, up);
            int seg = soft <= 0f ? 1 : Mathf.Clamp(Mathf.CeilToInt((y1 - y0) / 0.9f), 2, 9), start = b.v.Count;
            Color32 c = new Color(tint.r, tint.g, tint.b, Mathf.Clamp01(soft * 0.25f * (hangs ? 1.6f : 1f)));
            float phase = Mathf.Repeat(x * 0.37f + y * 0.11f, 1f);
            for (int k = 0; k <= seg; k++)
            {
                float t = k / (float)seg, yy = Mathf.Lerp(y0, y1, t), v = Mathf.Lerp(v0, v1, t);
                for (int e = 0; e < 2; e++)
                {
                    float xx = e == 0 ? x0 : x1;
                    b.v.Add(new Vector3(x + xx, y + yy, z));
                    b.uv.Add(new Vector2(e == 0 ? u0 : u1, v));
                    // bệ mỏng: từng góc bám theo độ lượn của đất để các khúc liền nhau
                    b.piv.Add(follow ? new Vector4(x + xx, y, phase, height) : new Vector4(x, y, phase, height));
                    b.c.Add(c);
                }
                if (k == seg) break;
                int a = start + k * 2;
                b.t.Add(a); b.t.Add(a + 2); b.t.Add(a + 1); b.t.Add(a + 1); b.t.Add(a + 2); b.t.Add(a + 3);
            }
        }

        void Upload(Batch b)
        {
            var g = new GameObject(b.layer.ToString()) { hideFlags = HideFlags.HideAndDontSave };
            g.transform.SetParent(b.parent, false);
            var m = new Mesh { name = "Decor", hideFlags = HideFlags.HideAndDontSave };
            if (b.v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(b.v); m.SetUVs(0, b.uv); m.SetUVs(1, b.piv); m.SetColors(b.c); m.SetTriangles(b.t, 0);
            m.RecalculateBounds();
            Bounds bo = m.bounds; bo.Expand(6f); m.bounds = bo;
            g.AddComponent<MeshFilter>().sharedMesh = m;
            var r = g.AddComponent<MeshRenderer>();
            LayerStyle s = layers[(int)b.layer];
            r.sharedMaterial = s.material; r.sortingOrder = s.order;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            _made.Add(g);
        }
    }
}
