using UnityEngine;
using UnityEngine.UI;

namespace SON.Chapter
{
    /// <summary>Tấm nền hộp thoại: hình thang mép vát có viền mảnh. <see cref="Graphic.color"/> là màu nền, trên nhạt dưới đậm.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class TalkPlate : MaskableGraphic
    {
        float _left, _right, _rim;
        Color _edge = Color.white;

        /// <summary>Độ vát tính bằng điểm: dương thì mép trên nhô ra ngoài hơn mép dưới.</summary>
        public void Shape(float left, float right, float rim, Color edge) { _left = left; _right = right; _rim = rim; _edge = edge; SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper h)
        {
            h.Clear();
            Rect r = rectTransform.rect;
            Quad(h, r, 0f, _edge * new Color(1f, 1f, 1f, color.a), 0f);
            Quad(h, r, _rim, color, 0.16f);
        }

        void Quad(VertexHelper h, Rect r, float inset, Color c, float shade)
        {
            // viền đều tay cả ở cạnh xiên: lùi theo phương ngang nhiều hơn chừng độ nghiêng
            float hgt = Mathf.Max(1f, r.height), l = inset * Mathf.Sqrt(1f + _left * _left / (hgt * hgt)), g = inset * Mathf.Sqrt(1f + _right * _right / (hgt * hgt)), k = inset / hgt;
            float x0 = r.xMin + l, x1 = r.xMax - g;
            Color top = Color.Lerp(c, new Color(1f, 1f, 1f, c.a), shade * 0.5f), low = Color.Lerp(c, new Color(0f, 0f, 0f, c.a), shade);
            int n = h.currentVertCount;
            Vert(h, x0 + _left * k, r.yMax - inset, top);
            Vert(h, x1 - _right * k, r.yMax - inset, top);
            Vert(h, x1 - _right * (1f - k), r.yMin + inset, low);
            Vert(h, x0 + _left * (1f - k), r.yMin + inset, low);
            h.AddTriangle(n, n + 1, n + 2);
            h.AddTriangle(n, n + 2, n + 3);
        }

        static void Vert(VertexHelper h, float x, float y, Color c)
        {
            UIVertex v = UIVertex.simpleVert;
            v.position = new Vector3(x, y);
            v.color = c;
            h.AddVert(v);
        }
    }
}
