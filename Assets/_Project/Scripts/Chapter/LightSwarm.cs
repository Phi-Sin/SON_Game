using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Đàn đốm sáng tự xếp thành hình rồi cử động: hoa nở, cá voi bơi, hạc bay, đàn cá, bánh răng quay, trang sách lật, đội quân đứng chào, mặt trời.
    /// Dùng cho các hiện tượng lạ trong phân cảnh. Số đốm cố định, chỉ bật khi đang diễn.
    /// </summary>
    public class LightSwarm : MonoBehaviour
    {
        const int Count = 170;
        const float Dot = 0.95f;

        readonly SpriteRenderer[] _r = new SpriteRenderer[Count];
        readonly Vector2[] _p = new Vector2[Count], _v = new Vector2[Count], _slot = new Vector2[Count];
        readonly float[] _seed = new float[Count];
        string _shape = "";
        Vector2 _at;
        float _size, _time, _alpha, _target, _unit;
        Color _color;

        public static LightSwarm Create(Transform parent)
        {
            var g = new GameObject("LightSwarm");
            g.transform.SetParent(parent, false);
            return g.AddComponent<LightSwarm>();
        }

        void Awake()
        {
            Sprite s = SpriteBankSO.Frame("fx_glow");
            _unit = s != null ? Dot / Mathf.Max(0.01f, s.bounds.size.x) : 1f;
            for (int i = 0; i < Count; i++)
            {
                var g = new GameObject("Mote");
                g.transform.SetParent(transform, false);
                _r[i] = g.AddComponent<SpriteRenderer>();
                _r[i].sprite = s;
                if (SpriteBankSO.Current != null) _r[i].sharedMaterial = SpriteBankSO.Current.additive;
                _r[i].sortingOrder = SortOrder.Player + 3;
                _seed[i] = Mathf.Repeat(i * 0.61803f, 1f);
            }
            gameObject.SetActive(false);
        }

        /// <summary>Xếp thành hình <paramref name="shape"/> quanh <paramref name="at"/>; đang có hình khác thì các đốm bay sang hình mới.</summary>
        public void Form(string shape, Vector2 at, float size, Color c)
        {
            bool fresh = !gameObject.activeSelf;
            gameObject.SetActive(true);
            _shape = shape;
            _at = at;
            _size = size;
            _color = c;
            _target = 1f;
            for (int i = 0; i < Count; i++)
            {
                _slot[i] = Slot(shape, i, _seed[i]);
                if (!fresh) continue;
                float a = _seed[i] * 97f;
                _p[i] = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * size * (1.6f + _seed[i]);
                _v[i] = Vector2.zero;
            }
            if (fresh) { _time = 0f; _alpha = 0f; }
        }

        public void Disperse()
        {
            if (_target <= 0f) return;
            _target = 0f;
            for (int i = 0; i < Count; i++) _v[i] += new Vector2(Mathf.Cos(_seed[i] * 61f), Mathf.Sin(_seed[i] * 61f) + 0.6f) * _size * (0.6f + _seed[i]);
        }

        void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            _time += dt;
            _alpha = Mathf.MoveTowards(_alpha, _target, dt * 0.8f);
            if (_alpha <= 0f && _target <= 0f) { gameObject.SetActive(false); return; }
            for (int i = 0; i < Count; i++)
            {
                if (_target > 0f)
                {
                    Vector2 goal = _at + Move(_shape, _slot[i], _seed[i], _time) * _size;
                    _p[i] = Vector2.SmoothDamp(_p[i], goal, ref _v[i], 0.35f + 0.5f * _seed[i], Mathf.Infinity, dt);
                }
                else { _p[i] += _v[i] * dt; _v[i] *= 1f - 0.9f * dt; }
                float tw = 0.65f + 0.35f * Mathf.Sin(_time * (3f + 4f * _seed[i]) + i);
                Transform t = _r[i].transform;
                t.position = new Vector3(_p[i].x, _p[i].y, -0.35f);
                float k = _unit * (0.55f + 0.75f * _seed[i]) * (0.8f + 0.3f * tw);
                t.localScale = new Vector3(k, k, 1f);
                Color c = Color.Lerp(_color, Color.white, _seed[i] * 0.45f);
                c.a = _alpha * tw;
                _r[i].color = c;
            }
        }

        static Vector2 Polar(float a, float r) => new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);

        /// <summary>Chỗ của đốm thứ i trong hình, tọa độ −1..1.</summary>
        static Vector2 Slot(string shape, int i, float s)
        {
            float k = i / (float)Count, a = k * Mathf.PI * 2f;
            switch (shape)
            {
                case "flower":
                {
                    if (i % 6 == 0) return Polar(a * 7f, 0.17f * Mathf.Sqrt(s));
                    return Polar(a, (0.28f + 0.72f * Mathf.Abs(Mathf.Cos(a * 2.5f))) * (i % 3 == 0 ? 0.62f : 1f));
                }
                case "gear":
                {
                    if (i % 5 == 0) return Polar(a * 5f, 0.3f);
                    if (i % 5 == 1) return Polar(Mathf.Floor(k * 6f) / 6f * Mathf.PI * 2f, 0.3f + 0.46f * s);
                    float tooth = Mathf.Repeat(k * 12f, 1f) < 0.5f ? 1f : 0.8f;
                    return Polar(a, tooth);
                }
                case "sun":
                {
                    if (i % 3 != 0) return Polar(a * 3f, 0.5f * (i % 3 == 1 ? 1f : Mathf.Sqrt(s)));
                    return Polar(Mathf.Floor(k * 12f) / 12f * Mathf.PI * 2f, 0.62f + 0.38f * s);
                }
                case "whale":
                {
                    if (i % 7 == 0) return new Vector2(0.78f + 0.3f * s, (i % 2 == 0 ? 1f : -1f) * 0.34f * s); // đuôi chẻ
                    if (i % 7 == 1) return new Vector2(-0.28f + 0.28f * s, -0.24f - 0.34f * s); // vây ngực
                    float x = Mathf.Lerp(-1f, 0.8f, Mathf.Repeat(k * 2f, 1f)), b = 0.36f * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((x + 0.35f) / (x < -0.35f ? 0.65f : 1.2f), 2f)));
                    return new Vector2(x, i % 4 == 0 ? Mathf.Lerp(-b, b, s) : k < 0.5f ? b : -b);
                }
                case "city": // thành phố cát: bảy tòa tháp cao thấp, đỉnh nhọn
                {
                    int tower = i % 7;
                    float h = 0.55f + 0.42f * Mathf.Abs(Mathf.Sin(tower * 2.3f + 0.7f)), x = (tower - 3) * 0.29f, w = 0.1f;
                    if (i % 5 == 0) return new Vector2(x + Mathf.Lerp(-w, w, s), -0.6f + h + (1f - Mathf.Abs(s * 2f - 1f)) * 0.22f);
                    return new Vector2(x + (i % 2 == 0 ? -w : w), -0.6f + s * h);
                }
                case "rain": return new Vector2(Mathf.Repeat(i * 0.61803f, 1f) * 2f - 1f, s * 2f - 1f);
                case "phoenix": // đầu, thân, hai cánh dang và ba dải đuôi
                {
                    int part = i % 8;
                    if (part == 0) return new Vector2(0f, 0.34f) + Polar(a * 3f, 0.09f);
                    if (part == 1) return new Vector2(0.05f * Mathf.Sin(i), Mathf.Lerp(0.26f, -0.16f, s));
                    if (part < 6) { float q = part % 2 == 0 ? 1f : -1f; return new Vector2(q * Mathf.Lerp(0.06f, 1f, s), 0.12f + 0.5f * Mathf.Sin(s * 2.4f) - (part > 3 ? 0.26f * s : 0f)); }
                    return new Vector2((i % 3 - 1) * 0.3f * s, Mathf.Lerp(-0.16f, -0.95f, s) + 0.06f * Mathf.Sin(s * 9f));
                }
                case "crane":
                {
                    int part = i % 6;
                    if (part == 0) return new Vector2(Mathf.Lerp(-0.12f, -0.62f, s), Mathf.Lerp(0.02f, 0.34f, s) + 0.08f * Mathf.Sin(s * 3f)); // cổ
                    if (part == 1) return new Vector2(Mathf.Lerp(0.16f, 0.62f, s), Mathf.Lerp(0f, -0.1f, s)); // đuôi
                    if (part == 2) return new Vector2(Mathf.Lerp(-0.18f, 0.22f, s), 0.1f * Mathf.Sin(i)); // thân
                    float w = Mathf.Sqrt(s), side = part < 5 && i % 2 == 0 ? 1f : 0.86f; // cánh
                    return new Vector2(0.02f + 0.34f * w * (k - 0.5f) * 2f, 0.06f + side * w);
                }
                case "book":
                {
                    float side = i % 2 == 0 ? 1f : -1f, u = s;
                    if (i % 5 == 0) return new Vector2(side * u, 0.12f * Mathf.Sin(u * Mathf.PI) - 0.52f);
                    float row = (i % 7) / 6f;
                    return new Vector2(side * u, Mathf.Lerp(-0.45f, 0.5f, row) + 0.14f * Mathf.Sin(u * Mathf.PI));
                }
                case "tree":
                {
                    if (i % 4 == 0) return new Vector2((0.05f + 0.1f * (1f - s) * (1f - s)) * (i % 8 == 0 ? 1f : -1f), Mathf.Lerp(-0.95f, 0.1f, s)); // thân
                    if (i % 4 == 1) { float side = i % 8 == 1 ? 1f : -1f; return new Vector2(side * 0.62f * s, -0.05f + 0.5f * s); } // cành
                    int blob = i % 3; // ba vòm lá
                    return new Vector2((blob - 1) * 0.5f, blob == 1 ? 0.62f : 0.36f) + Polar(a * 3f, 0.38f * (i % 2 == 0 ? 1f : Mathf.Sqrt(s)));
                }
                case "deer":
                {
                    int part = i % 8;
                    if (part < 2) return new Vector2(0.12f, 0.02f) + new Vector2(Mathf.Cos(a * 4f) * 0.46f, Mathf.Sin(a * 4f) * 0.2f); // thân
                    if (part == 2) return new Vector2(Mathf.Lerp(-0.28f, -0.5f, s), Mathf.Lerp(0.1f, 0.5f, s)); // cổ
                    if (part == 3) return new Vector2(-0.6f, 0.52f) + Polar(a * 8f, 0.1f); // đầu
                    if (part < 6) { int leg = i / 8 % 4; return new Vector2(new[] { -0.26f, -0.12f, 0.36f, 0.5f }[leg] + 0.04f * Mathf.Sin(s * 4f), Mathf.Lerp(-0.1f, -0.92f, s)); }
                    float bend = i % 16 < 8 ? -1f : 1f; // gạc xòe
                    return new Vector2(-0.56f + bend * 0.34f * s, 0.62f + 0.42f * Mathf.Sqrt(s)) + (i % 5 == 0 ? new Vector2(0f, 0.14f * s) : Vector2.zero);
                }
                case "butterfly":
                {
                    float w = Mathf.Exp(Mathf.Cos(a)) - 2f * Mathf.Cos(4f * a) + Mathf.Pow(Mathf.Sin(a / 12f), 5f); // đường cong cánh bướm
                    return i % 9 == 0 ? new Vector2(0f, Mathf.Lerp(-0.35f, 0.35f, s)) : new Vector2(Mathf.Sin(a) * w, Mathf.Cos(a) * w) * 0.3f * (i % 3 == 0 ? 0.6f : 1f);
                }
                case "army":
                {
                    // năm người lính: vòng đầu, áo choàng hình thang, cây giáo
                    int man = i % 5, d = i / 5;
                    float x = (man - 2) * 0.46f, sc = man == 2 ? 1f : 0.88f;
                    if (d < 9) return new Vector2(x, 0.34f * sc) + Polar(d / 9f * Mathf.PI * 2f, 0.085f);
                    if (d < 17) { float u = (d - 9) / 7f; return new Vector2(x - Mathf.Lerp(0.07f, 0.16f, u), Mathf.Lerp(0.2f, -0.55f, u) * sc); }
                    if (d < 25) { float u = (d - 17) / 7f; return new Vector2(x + Mathf.Lerp(0.07f, 0.16f, u), Mathf.Lerp(0.2f, -0.55f, u) * sc); }
                    return new Vector2(x + 0.22f, Mathf.Lerp(-0.55f, 0.75f, (d - 25) / 8f) * sc);
                }
                default: // fish: đàn cá nhỏ
                {
                    int f = i % 14;
                    Vector2 c = new Vector2(Mathf.Repeat(f * 0.618f, 1f) * 2f - 1f, Mathf.Repeat(f * 0.381f + 0.2f, 1f) * 1.2f - 0.6f);
                    float x = (i / 14) / 12f;
                    return c + new Vector2((x - 0.5f) * 0.26f, (x > 0.8f ? 0.06f : 0.045f * Mathf.Sin(x * Mathf.PI)) * (i % 2 == 0 ? 1f : -1f));
                }
            }
        }

        /// <summary>Cử động của hình theo thời gian.</summary>
        static Vector2 Move(string shape, Vector2 p, float s, float t)
        {
            switch (shape)
            {
                case "flower": { float open = Mathf.SmoothStep(0.25f, 1f, t / 3f), r = t * 0.12f; return Turn(p * open, r); }
                case "gear": return Turn(p, t * 0.45f);
                case "sun": return Turn(p * (1f + 0.05f * Mathf.Sin(t * 2f)), t * 0.1f);
                case "whale": return new Vector2(p.x - t * 0.1f + 0.35f, p.y + 0.16f * Mathf.Max(0f, p.x + 0.2f) * Mathf.Sin(t * 1.7f - p.x * 1.4f) + 0.08f * Mathf.Sin(t * 0.8f));
                case "city": { float up = Mathf.SmoothStep(0f, 1f, t / 2.2f); return new Vector2(p.x, Mathf.Lerp(-0.7f, p.y, up)); }
                case "rain": return new Vector2(p.x, Mathf.Repeat(p.y + 1f + t * (0.4f + 0.3f * Mathf.Abs(p.x)), 2f) - 1f); // rơi ngược lên trời
                case "phoenix": { float wing = Mathf.Abs(p.x) > 0.12f && p.y > -0.2f ? Mathf.Abs(p.x) * 0.34f * Mathf.Sin(t * 2.6f) : 0f; return new Vector2(p.x, p.y + wing + 0.05f * Mathf.Sin(t * 1.3f)); }
                case "crane": { float wing = p.y > 0.12f && Mathf.Abs(p.x) < 0.4f ? Mathf.Cos(t * 2.4f) : 1f; return new Vector2(p.x - t * 0.06f + 0.2f, p.y * wing + 0.05f * Mathf.Sin(t * 2.4f)); }
                case "book": return new Vector2(p.x * (0.92f + 0.08f * Mathf.Sin(t * 1.3f)), p.y + 0.1f * Mathf.Abs(p.x) * Mathf.Sin(t * 1.3f));
                case "tree": { float up = Mathf.SmoothStep(0f, 1f, t / 2.6f), sway = 0.05f * Mathf.Max(0f, p.y) * Mathf.Sin(t * 1.2f); return new Vector2(p.x * up + sway, Mathf.Lerp(-0.95f, p.y, up)); }
                case "deer": return new Vector2(p.x - t * 0.05f + 0.12f, p.y + (p.y < -0.12f ? 0.05f * Mathf.Sin(t * 3f + p.x * 9f) * (-p.y) : 0.02f * Mathf.Sin(t * 1.5f)));
                case "butterfly": return new Vector2(p.x * (0.45f + 0.55f * Mathf.Abs(Mathf.Cos(t * 2.2f))), p.y + 0.08f * Mathf.Sin(t * 1.6f));
                case "army": return new Vector2(p.x, p.y + 0.01f * Mathf.Sin(t * 2f + s * 6f));
                default: return new Vector2(Mathf.Repeat(p.x - t * (0.12f + 0.03f * Mathf.Round(p.y * 4f)) + 1.3f, 2.6f) - 1.3f, p.y + 0.06f * Mathf.Sin(t * 1.6f + p.x * 5f));
            }
        }

        static Vector2 Turn(Vector2 p, float a) { float c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c); }
    }
}
