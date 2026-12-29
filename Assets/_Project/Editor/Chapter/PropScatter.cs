using System;
using System.Collections.Generic;
using System.Linq;
using SON.Chapter;
using SON.VFX;
using UnityEngine;

namespace SON.EditorTools.Chapter
{
    /// <summary>
    /// Rải công trình và vật thể của một khu theo bản đồ: công trình lớn sau đường đi, vật vừa và đồ đập vỡ được trên sàn, vật sáng, vật treo,
    /// bánh răng, đàn bướm và chim. Vị trí suy ra từ số ngẫu nhiên cố định nên lần dựng nào cũng như nhau; chỗ có việc để làm thì chừa trống.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // chỉ dùng trong một lần dựng
    public class PropScatter
    {
        const float T = LevelFile.Tile;

        /// <summary>Độ dày của từng loại (khoảng cách trung bình giữa hai vật, theo u; 0 = không có).</summary>
        struct Density { public float big, mid, small, glow, hang, wheel, birds; }
        static Density Of(string theme) => theme switch
        {
            "HoangMac" => new Density { big = 24f, mid = 13f, small = 17f, glow = 15f, hang = 0f, wheel = 0f, birds = 38f },
            "NgoaiO" => new Density { big = 22f, mid = 12f, small = 12f, glow = 13f, hang = 13f, wheel = 60f, birds = 46f },
            "Xuong" => new Density { big = 20f, mid = 11f, small = 12f, glow = 15f, hang = 12f, wheel = 21f, birds = 0f },
            "ThuVien" => new Density { big = 17f, mid = 10f, small = 9f, glow = 14f, hang = 12f, wheel = 0f, birds = 0f },
            "KhoVuKhi" => new Density { big = 20f, mid = 9f, small = 12f, glow = 13f, hang = 11f, wheel = 50f, birds = 0f },
            "DaiTanTich" => new Density { big = 20f, mid = 13f, small = 15f, glow = 9f, hang = 15f, wheel = 0f, birds = 40f },
            "DongCo" => new Density { big = 22f, mid = 12f, small = 11f, glow = 14f, hang = 0f, wheel = 0f, birds = 26f },
            "Rung" => new Density { big = 15f, mid = 10f, small = 9f, glow = 9f, hang = 14f, wheel = 0f, birds = 34f },
            "ReCay" => new Density { big = 17f, mid = 10f, small = 10f, glow = 9f, hang = 12f, wheel = 0f, birds = 0f },
            "HemNui" => new Density { big = 20f, mid = 12f, small = 11f, glow = 15f, hang = 0f, wheel = 0f, birds = 30f },
            "MoQuang" => new Density { big = 17f, mid = 10f, small = 10f, glow = 8f, hang = 12f, wheel = 44f, birds = 0f },
            "ThacNuoc" => new Density { big = 19f, mid = 11f, small = 10f, glow = 12f, hang = 0f, wheel = 60f, birds = 32f },
            "ThanhPhoChim" => new Density { big = 16f, mid = 10f, small = 9f, glow = 8f, hang = 13f, wheel = 0f, birds = 0f },
            "TroNui" => new Density { big = 19f, mid = 11f, small = 11f, glow = 11f, hang = 0f, wheel = 0f, birds = 40f },
            "MiengLua" => new Density { big = 17f, mid = 10f, small = 10f, glow = 9f, hang = 13f, wheel = 0f, birds = 0f },
            "TamDia" => new Density { big = 18f, mid = 11f, small = 10f, glow = 8f, hang = 13f, wheel = 0f, birds = 0f },
            _ => new Density { big = 26f, mid = 16f, small = 17f, glow = 11f, hang = 22f, wheel = 0f, birds = 0f },
        };

        readonly LevelFile _l;
        readonly PropAtlas _a;
        readonly Transform _root, _barren, _alive;
        readonly Action<float, float, float, Color, float> _light;
        readonly Func<Transform, float, float, float, Color, SpriteRenderer> _glow;
        readonly Material _far;
        readonly List<LevelEnt> _hot = new List<LevelEnt>();
        readonly Dictionary<string, Queue<string>> _bags = new Dictionary<string, Queue<string>>();
        readonly List<Vector3> _taken = new List<Vector3>(); // x, y, nửa bề rộng của vật vừa / nhỏ đã đặt
        System.Random _r;
        public int Count { get; private set; }

        public PropScatter(LevelFile l, PropAtlas a, Transform root, Transform barren, Transform alive, Action<float, float, float, Color, float> light, Func<Transform, float, float, float, Color, SpriteRenderer> glow)
        {
            _l = l; _a = a; _root = root; _barren = barren; _alive = alive; _light = light; _glow = glow;
            _far = SpriteSheets.Make("SpriteProp_Far", "SON/Sprite", m => { m.SetFloat("_Lit", 1f); m.SetFloat("_Haze", 0.38f); });
            int seed = 17;
            foreach (char c in l.name) seed = seed * 31 + c;
            _r = new System.Random(seed);
            foreach (LevelEnt e in l.ents) if (e.t != "prop" && e.t != "ore" && e.t != "hint" && e.t != "tree" && e.t != "vista" && e.t != "critter") _hot.Add(e);
        }

        float R(float a, float b) => a + (float)_r.NextDouble() * (b - a);
        bool Ok(float p) => _r.NextDouble() < p;
        bool Air(int x, int y) { char c = _l.At(x, y); return c == '.' || c == ' ' || c == '-'; }

        /// <summary>Bốc lần lượt cả túi rồi mới xáo lại, để mọi hình đều xuất hiện và không lặp cạnh nhau.</summary>
        string Next(string k, Func<PropAtlas.Item, bool> fits)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                if (!_bags.TryGetValue(k, out var q) || q.Count == 0)
                    _bags[k] = q = new Queue<string>(_a.Items.Where(i => i.k == k).Select(i => Base(i.n)).Distinct().OrderBy(_ => _r.Next()).GroupBy(n => n.StartsWith("armor") ? "armor" : n).Select(g => g.First())); // mỗi lượt chỉ một bộ giáp, kẻo cả kho toàn hình nhân
                for (int i = q.Count; i > 0; i--)
                {
                    string n = q.Dequeue();
                    if (fits(Any(n))) return n;
                    q.Enqueue(n);
                }
                _bags[k] = null;
                _bags.Remove(k);
            }
            return null;
        }

        static string Base(string n) => n.EndsWith("_B") || n.EndsWith("_R") ? n.Substring(0, n.Length - 2) : n;
        PropAtlas.Item Any(string n) => _a.Has(n) ? _a.Get(n) : _a.Has(n + "_B") ? _a.Get(n + "_B") : _a.Get(n + "_R");

        bool Clear(float x, float y, float r, bool strict = false)
        {
            foreach (LevelEnt e in _hot)
            {
                if (!strict && (e.t == "enemy" || e.t == "zone" || e.t == "lamp" || e.t == "hang")) continue;
                if (Mathf.Abs(e.x - x) < (e.t == "site" ? r + 8f : r) && Mathf.Abs(e.y - y) < 9f) return false; // công trình căn cứ chiếm cả một dải đất
            }
            return true;
        }

        bool Free(float x, float y, float half)
        {
            foreach (Vector3 t in _taken) if (Mathf.Abs(t.y - y) < 4f && Mathf.Abs(t.x - x) < half + t.z) return false;
            return true;
        }

        // ---------- đặt một vật ----------

        SpriteRenderer Sprite(Transform p, string n, float x, float y, float z, int order, float scale, bool flip, float grey, Material m = null)
        {
            SpriteRenderer r = ChapterContentBuilder.Sprite(p, n, _a.Sprite(n), Vector3.zero, order);
            if (m != null) r.sharedMaterial = m;
            r.transform.position = new Vector3(x, y, z);
            r.transform.localScale = Vector3.one * scale;
            r.flipX = flip;
            r.color = new Color(grey, grey, grey);
            Count++;
            return r;
        }

        /// <summary>Đặt một vật theo tên gốc; vật có hai bản thì mỗi bản nằm ở nhánh hoang tàn / hồi sinh của khu.</summary>
        public SpriteRenderer Put(string n, float x, float y, float z, int order, float scale = 1f, bool flip = false, float grey = 1f, Material m = null, Transform parent = null, bool light = true)
        {
            if (_a.Has(n)) return One(n, parent != null ? parent : _root, x, y, z, order, scale, flip, grey, m, light);
            SpriteRenderer a = _a.Has(n + "_B") ? One(n + "_B", _barren, x, y, z, order, scale, flip, grey, m, light) : null;
            SpriteRenderer b = _a.Has(n + "_R") ? One(n + "_R", _alive, x, y, z, order, scale, flip, grey, m, light) : null;
            return a != null ? a : b;
        }

        SpriteRenderer One(string n, Transform parent, float x, float y, float z, int order, float scale, bool flip, float grey, Material m, bool light)
        {
            PropAtlas.Item i = _a.Get(n);
            SpriteRenderer r = Sprite(parent, n, x, y, z, order, scale, flip, grey, m);
            var glows = new List<SpriteRenderer>();
            foreach (PropAtlas.LampInfo l in i.lamps)
            {
                float lx = x + (flip ? -l.x : l.x) * scale, ly = y + l.y * scale, size = l.r * scale * (i.act == "light" ? 3.4f : 2.5f);
                if (glows.Count < 4)
                {
                    Color c = l.Color; c.a = m == _far ? 0.16f : 0.42f;
                    SpriteRenderer g = _glow(r.transform, lx, ly, size / scale, c);
                    g.transform.position = new Vector3(lx, ly, z - 0.05f);
                    g.sortingOrder = order + 1;
                    glows.Add(g);
                }
            }
            if (light && i.lamps.Length > 0 && m != _far)
            {
                PropAtlas.LampInfo l = i.lamps.OrderByDescending(q => q.r).First();
                _light(x + (flip ? -l.x : l.x) * scale, y + l.y * scale, Mathf.Clamp(l.r * scale * 3.6f, 6f, 17f), l.Color, 0.42f);
            }
            var box = new Vector2(i.w / PropAtlas.Ppu * scale, i.h / PropAtlas.Ppu * scale);
            Color tint = i.lamps.Length > 0 ? i.lamps[0].Color : new Color(1f, 0.82f, 0.55f);
            if (m == _far) return r;
            switch (i.act)
            {
                case "light": r.gameObject.AddComponent<PropGlow>().Configure(r, glows.ToArray(), box, tint); break;
                case "sway": case "ring": r.gameObject.AddComponent<PropSway>().Configure(new Vector2(box.x, i.Down * scale), i.act == "ring", tint); break;
                case "break": r.gameObject.AddComponent<PropBreak>().Configure(box * 0.92f, n.StartsWith("pot") ? 0 : 1, tint); break;
                default:
                    foreach (SpriteRenderer g in glows) g.gameObject.AddComponent<Flicker>().Configure(0.14f, 2.4f + x % 1f);
                    break;
            }
            if (i.vx != 0f || i.vy != 0f)
            {
                SpriteRenderer v = Sprite(r.transform, "valve_0", x + (flip ? -i.vx : i.vx) * scale, y + i.vy * scale, z - 0.1f, order + 1, 0.52f, false, 1f);
                v.gameObject.AddComponent<PropSpin>().Configure(1f, 0f, true, new Color(1f, 0.75f, 0.5f));
            }
            return r;
        }

        // ---------- rải ----------

        struct Run { public int x0, x1, y; public bool thin; }

        List<Run> Runs()
        {
            var o = new List<Run>();
            for (int y = 1; y < _l.h - 1; y++)
                for (int x = 1; x < _l.w - 1; x++)
                {
                    bool Floor(int i) => _l.Solid(i, y - 1) && Air(i, y);
                    if (!Floor(x)) continue;
                    int a = x;
                    while (x + 1 < _l.w - 1 && Floor(x + 1)) x++;
                    o.Add(new Run { x0 = a, x1 = x + 1, y = y });
                }
            for (int y = 1; y < _l.h - 1; y++)
                for (int x = 1; x < _l.w - 1; x++)
                {
                    if (_l.At(x, y) != '-') continue;
                    int a = x;
                    while (_l.At(x + 1, y) == '-') x++;
                    o.Add(new Run { x0 = a, x1 = x + 1, y = y + 1, thin = true });
                }
            return o;
        }

        float Room(float x, int y) { int tx = Mathf.FloorToInt(x / T), n = 0; while (n < 20 && Air(tx, y + n)) n++; return n * T; }
        float Room(float a, float b, int y) { float m = 99f; for (float x = a; x <= b; x += 1f) m = Mathf.Min(m, Room(x, y)); return m; }

        /// <summary>Khoảng trống bắt buộc quanh sân boss: chỉ rải vật ở phía sau.</summary>
        public Rect Arena;
        bool InArena(float x) => Arena.width > 0f && x > Arena.xMin && x < Arena.xMax;

        public void Scatter()
        {
            Density d = Of(_l.theme);
            foreach (Run r in Runs())
            {
                float a = r.x0 * T, b = r.x1 * T, y = r.y * T;
                if (r.thin) { Thin(r, a, b, y, d); continue; }
                Bigs(r, a, b, y, d);
                Mids(r, a, b, y, d);
                Smalls(r, a, b, y, d);
                Glows(r, a, b, y, d);
                Wheels(r, a, b, y, d);
                Birds(a, b, y, d);
            }
            Hangs(d);
        }

        void Bigs(Run r, float a, float b, float y, Density d)
        {
            for (float x = a + R(4f, d.big * 0.6f); x < b - 3f; x += R(0.7f, 1.3f) * d.big)
            {
                float s = R(0.95f, 1.2f), cx = x;
                string n = Next("big", i => cx - i.Left * s * 0.8f > a && cx + i.Right * s * 0.8f < b && Room(cx - i.Left * s * 0.7f, cx + i.Right * s * 0.7f, r.y) > i.Up * s * 0.88f && Clear(cx, y, i.w / PropAtlas.Ppu * 0.3f + 2f));
                if (n != null) Put(n, x, y - 0.35f, 1.8f, SortOrder.BackProps + 2, s, Ok(0.4f) && !n.StartsWith("house"), 0.86f);
                // thêm một dãy mờ sương phía xa cho phần nhìn ra trời
                float fx = x + d.big * R(0.35f, 0.65f), fs = R(1f, 1.35f);
                if (_l.At(Mathf.FloorToInt(fx / T), r.y + 2) != ' ' || fx > b) continue;
                string f = Next("big", i => fx - i.Left * fs * 0.6f > a && fx + i.Right * fs * 0.6f < b && Room(fx - i.Left * fs * 0.5f, fx + i.Right * fs * 0.5f, r.y) > i.Up * fs * 0.8f);
                if (f != null) Put(f, fx, y - 0.6f, 6.2f, SortOrder.DeepGround + 2, fs, Ok(0.5f), 0.8f, _far, null, false);
            }
        }

        void Mids(Run r, float a, float b, float y, Density d)
        {
            for (float x = a + R(1.5f, d.mid); x < b - 1.5f; x += R(0.6f, 1.4f) * d.mid)
            {
                float s = R(0.92f, 1.12f), cx = x;
                string n = Next("mid", i => cx - i.Left * s * 0.85f > a && cx + i.Right * s * 0.85f < b && Room(cx - i.Left * s * 0.8f, cx + i.Right * s * 0.8f, r.y) > i.Up * s * 0.95f && Clear(cx, y, i.w / PropAtlas.Ppu * 0.4f + 1.6f) && Free(cx, y, i.w / PropAtlas.Ppu * 0.42f));
                if (n == null) continue;
                // sân boss: đồ vật lùi ra sau, chìm trong sương, để SON, điểm yếu và vùng báo đòn nổi hẳn lên
                if (InArena(x)) { Put(n, x, y - 0.4f, 5f, SortOrder.DeepGround + 3, s * 1.15f, Ok(0.5f), 0.6f, _far, null, false); continue; }
                Put(n, x, y - 0.22f, 1f, SortOrder.Props - 2, s, Ok(0.5f), 0.95f);
                _taken.Add(new Vector3(x, y, Any(n).w / PropAtlas.Ppu * 0.42f));
            }
        }

        void Smalls(Run r, float a, float b, float y, Density d)
        {
            for (float x = a + R(1.5f, d.small); x < b - 1.2f; x += R(0.6f, 1.4f) * d.small)
            {
                if (InArena(x)) continue;
                int n = _r.Next(1, 4);
                for (int k = 0; k < n; k++)
                {
                    float px = x + k * R(1.5f, 2.1f);
                    if (px > b - 1.1f || !Clear(px, y, 2.6f) || !Free(px, y, 0.9f) || Room(px, r.y) < 4f) continue;
                    string name = Next("small", _ => true);
                    if (name == null) return;
                    Put(name, px, y - 0.14f, 0.3f, SortOrder.Props + 4, R(0.86f, 1.12f), Ok(0.5f), 1f);
                    _taken.Add(new Vector3(px, y, 0.9f));
                }
            }
        }

        void Glows(Run r, float a, float b, float y, Density d)
        {
            for (float x = a + R(1f, d.glow); x < b - 1f; x += R(0.6f, 1.4f) * d.glow)
            {
                if (InArena(x)) continue;
                float cx = x;
                string n = Next("glow", i => Room(cx, r.y) > i.Up + 1f && cx - i.Left * 0.6f > a && cx + i.Right * 0.6f < b && Clear(cx, y, 2.4f) && Free(cx, y, i.w / PropAtlas.Ppu * 0.3f));
                if (n == null) continue;
                Put(n, x, y - 0.2f, 0.7f, SortOrder.Props + 1, R(0.8f, 1.1f), Ok(0.5f), 1f);
                PropAtlas.Item it = Any(n);
                _taken.Add(new Vector3(x, y, it.w / PropAtlas.Ppu * 0.3f));
                if (Ok(0.42f)) Moths(x, y + it.Up * 0.8f + 0.8f);
            }
        }

        void Wheels(Run r, float a, float b, float y, Density d)
        {
            if (d.wheel <= 0f) return;
            for (float x = a + R(5f, d.wheel); x < b - 5f; x += R(0.7f, 1.3f) * d.wheel)
            {
                float room = Room(x, r.y);
                if (room < 9f || InArena(x)) continue;
                int k = _r.Next(1, 3);
                float ra = new[] { 1.45f, 2.45f, 3.65f }[k], cy = y + Mathf.Min(room - ra - 0.6f, R(4.5f, 9f)), dir = Ok(0.5f) ? 1f : -1f, rb = 1.45f, an = R(-0.6f, 0.6f);
                Wheel(k, x, cy, ra, 10f * dir / ra * 2f);
                Wheel(0, x + Mathf.Cos(an) * (ra + rb), cy + Mathf.Sin(an) * (ra + rb), rb, -10f * dir / rb * 2f);
            }
        }

        void Wheel(int k, float x, float y, float radius, float speed)
        {
            if (!Air(Mathf.FloorToInt(x / T), Mathf.FloorToInt(y / T))) return;
            SpriteRenderer r = Sprite(_root, "wheel_" + k, x, y, 1.3f, SortOrder.BackProps + 5, 1f, false, 0.88f);
            r.gameObject.AddComponent<PropSpin>().Configure(radius, speed, false, new Color(1f, 0.75f, 0.4f));
        }

        void Birds(float a, float b, float y, Density d)
        {
            if (d.birds <= 0f) return;
            for (float x = a + R(6f, d.birds); x < b - 4f; x += R(0.7f, 1.3f) * d.birds)
            {
                if (!Clear(x, y, 6f, true)) continue;
                var g = new GameObject("Birds");
                g.transform.SetParent(_root, false);
                g.transform.position = new Vector3(x, y, 0f);
                int n = _r.Next(4, 8);
                var rs = new SpriteRenderer[n];
                for (int i = 0; i < n; i++) rs[i] = Sprite(g.transform, "bird_0", x + R(-3f, 3f), y + 0.02f, 0.15f, SortOrder.Props + 6, R(0.75f, 1f), Ok(0.5f), 1f);
                g.AddComponent<PropCritters>().Configure(rs, _a.Run("bird", 4), true, 3f);
            }
        }

        void Moths(float x, float y)
        {
            var g = new GameObject("Moths");
            g.transform.SetParent(_root, false);
            g.transform.position = new Vector3(x, y, 0f);
            int n = _r.Next(2, 5), kind = _r.Next(0, 3);
            var rs = new SpriteRenderer[n];
            for (int i = 0; i < n; i++) rs[i] = Sprite(g.transform, $"moth{kind}_0", x + R(-1.5f, 1.5f), y + R(-0.6f, 1.4f), 0.1f, SortOrder.Props + 7, R(0.5f, 0.85f), false, 1f);
            g.AddComponent<PropCritters>().Configure(rs, _a.Run("moth" + kind, 3), false, 2f);
        }

        void Thin(Run r, float a, float b, float y, Density d)
        {
            if (b - a < 6f) return;
            if (Ok(0.4f))
            {
                float x = Ok(0.5f) ? a + R(0.8f, 1.6f) : b - R(0.8f, 1.6f);
                string n = Ok(0.5f) ? "shroom_0" : Next("small", i => !i.n.StartsWith("sacks"));
                if (Clear(x, y, 2.4f)) Put(n, x, y - 0.08f, 0.3f, SortOrder.Props + 4, 0.75f, Ok(0.5f), 1f);
            }
            float mx = R(a + 1.5f, b - 1.5f), free = 0f;
            int ty = r.y - 2, tx = Mathf.FloorToInt(mx / T);
            while (free < 24f && Air(tx, ty)) { ty--; free += T; }
            if (d.hang > 0f && free > 9f && Ok(0.5f)) Put("lantern_0", mx, y - 0.7f, 0.5f, SortOrder.Props + 2, 0.72f);
        }

        void Hangs(Density d)
        {
            if (d.hang <= 0f) return;
            for (int y = 2; y < _l.h - 1; y++)
            {
                float next = R(0f, d.hang);
                for (int x = 1; x < _l.w - 1; x++)
                {
                    if (!_l.Solid(x, y) || !Air(x, y - 1)) { next = Mathf.Max(next, x * T + R(2f, d.hang * 0.7f)); continue; }
                    float cx = (x + 0.5f) * T;
                    if (cx < next) continue;
                    int n = 0;
                    while (n < 20 && Air(x, y - 1 - n)) n++;
                    float free = n * T, top = y * T;
                    string name = Next("hang", i => i.Down + 4.4f < free && Air(x - 1, y - 2) && Air(x + 1, y - 2));
                    if (name == null) continue;
                    next = cx + R(0.6f, 1.4f) * d.hang;
                    if (!Clear(cx, top - free, 2f)) continue;
                    Put(name, cx, top + 0.3f, 0.6f, SortOrder.Props + 2, R(0.9f, 1.15f), false, 1f);
                }
            }
        }
    }
}
