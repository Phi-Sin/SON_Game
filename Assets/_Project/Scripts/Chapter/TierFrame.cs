using SON.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace SON.Chapter
{
    /// <summary>Khung ô trang bị theo màu bậc. Bậc 7 chạy bảy màu vòng quanh khung; từ bậc 3 có thêm góc kim cương.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class TierFrame : MaskableGraphic
    {
        const int Steps = 10;
        int _tier = 1;
        float _thick = 5f;
        bool _dim;

        public void Set(int tier, float thick, bool dim = false)
        {
            if (_tier == tier && _thick == thick && _dim == dim) return;
            _tier = tier; _thick = thick; _dim = dim;
            SetVerticesDirty();
        }

        void Update() { if (_tier >= Tiers.Max && !_dim) SetVerticesDirty(); }

        Color At(float k, float light)
        {
            Color c = _dim ? new Color(0.3f, 0.28f, 0.34f) : _tier >= Tiers.Max ? Tiers.Hue(k - Time.unscaledTime * 0.35f) : Tiers.Color(_tier);
            c = light >= 0f ? Color.Lerp(c, Color.white, light) : Color.Lerp(c, Color.black, -light);
            c.a = color.a;
            return c;
        }

        protected override void OnPopulateMesh(VertexHelper h)
        {
            h.Clear();
            Rect r = rectTransform.rect;
            float t = _thick;
            // bốn cạnh, mỗi cạnh chia khúc để màu chạy mượt quanh khung
            Side(h, new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax), new Vector2(0f, -t), 0f, 0.25f);
            Side(h, new Vector2(r.xMax, r.yMax), new Vector2(r.xMax, r.yMin), new Vector2(-t, 0f), 0.25f, -0.1f);
            Side(h, new Vector2(r.xMax, r.yMin), new Vector2(r.xMin, r.yMin), new Vector2(0f, t), 0.5f, -0.3f);
            Side(h, new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(t, 0f), 0.75f, 0.05f);
            if (_tier < 3 || _dim) return;
            float d = t * (1.3f + _tier * 0.16f);
            Gem(h, new Vector2(r.xMin, r.yMax), d, 0f);
            Gem(h, new Vector2(r.xMax, r.yMax), d, 0.25f);
            Gem(h, new Vector2(r.xMax, r.yMin), d, 0.5f);
            Gem(h, new Vector2(r.xMin, r.yMin), d, 0.75f);
        }

        void Side(VertexHelper h, Vector2 a, Vector2 b, Vector2 inward, float k0, float light)
        {
            Vector2 along = (b - a).normalized * _thick;
            for (int i = 0; i < Steps; i++)
            {
                float u0 = i / (float)Steps, u1 = (i + 1f) / Steps;
                int n = h.currentVertCount;
                Vert(h, Vector2.Lerp(a, b, u0), At(k0 + u0 * 0.25f, light));
                Vert(h, Vector2.Lerp(a, b, u1), At(k0 + u1 * 0.25f, light));
                Vert(h, Vector2.Lerp(a + along, b - along, u1) + inward, At(k0 + u1 * 0.25f, light - 0.25f));
                Vert(h, Vector2.Lerp(a + along, b - along, u0) + inward, At(k0 + u0 * 0.25f, light - 0.25f));
                h.AddTriangle(n, n + 1, n + 2);
                h.AddTriangle(n, n + 2, n + 3);
            }
        }

        void Gem(VertexHelper h, Vector2 c, float d, float k)
        {
            int n = h.currentVertCount;
            Vert(h, c, At(k, 0.75f));
            Vert(h, c + new Vector2(0f, d), At(k, 0.35f));
            Vert(h, c + new Vector2(d, 0f), At(k, 0f));
            Vert(h, c + new Vector2(0f, -d), At(k, -0.35f));
            Vert(h, c + new Vector2(-d, 0f), At(k, 0.15f));
            for (int i = 0; i < 4; i++) h.AddTriangle(n, n + 1 + i, n + 1 + (i + 1) % 4);
        }

        static void Vert(VertexHelper h, Vector2 p, Color c) => h.AddVert(p, c, Vector4.zero);
    }
}
