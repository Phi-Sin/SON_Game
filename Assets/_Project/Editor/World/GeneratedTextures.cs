using System.IO;
using UnityEditor;
using UnityEngine;

namespace SON.EditorTools.World
{
    /// <summary>Ảnh phụ sinh bằng code cho importer: quầng sáng, tia nắng, hạt 1 px, chim (theo đúng cách vẽ của bản web).</summary>
    static class GeneratedTextures
    {
        /// <summary>Quầng tròn: alpha 1 ở tâm → 0.32 ở 45% bán kính → 0 ở 78% (radial-gradient của bản web). Mượt (bilinear) — §8.1 cho phép ánh sáng mượt phủ lên pixel.</summary>
        public static Texture2D Glow(string path) => Make(path, 64, 64, FilterMode.Bilinear, (x, y, w, h) =>
        {
            float dx = (x + 0.5f) / w * 2f - 1f, dy = (y + 0.5f) / h * 2f - 1f;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float a = r < 0.45f ? Mathf.Lerp(1f, 0.32f, r / 0.45f) : r < 0.78f ? Mathf.Lerp(0.32f, 0f, (r - 0.45f) / 0.33f) : 0f;
            return new Color(1f, 1f, 1f, a);
        });

        /// <summary>5 tia toả xuống từ đỉnh giữa ảnh (góc 58°, 30°, 4°, −26°, −54°), sáng ở gốc rồi nhạt dần.</summary>
        public static Texture2D Rays(string path)
        {
            float[] angles = { 58f, 30f, 4f, -26f, -54f };
            return Make(path, 256, 128, FilterMode.Bilinear, (x, y, w, h) =>
            {
                // gốc tia ở giữa mép trên; toạ độ theo đơn vị chiều dài tia
                float px = ((x + 0.5f) / w - 0.5f) * 2f;
                float py = 1f - (y + 0.5f) / h;
                float a = 0f;
                foreach (float deg in angles)
                {
                    float rad = deg * Mathf.Deg2Rad;
                    // trục tia hướng xuống, quay quanh gốc
                    Vector2 axis = new Vector2(-Mathf.Sin(rad), Mathf.Cos(rad));
                    Vector2 p = new Vector2(px, py);
                    float along = Vector2.Dot(p, axis);
                    if (along <= 0f || along >= 1f) continue;
                    float across = Mathf.Abs(p.x * axis.y - p.y * axis.x);
                    float halfWidth = Mathf.Lerp(0.012f, 0.07f, along);
                    float edge = Mathf.Clamp01(1f - across / halfWidth);
                    float fade = along < 0.55f ? Mathf.Lerp(0.32f, 0.1f, along / 0.55f) : Mathf.Lerp(0.1f, 0f, (along - 0.55f) / 0.45f);
                    a = Mathf.Max(a, edge * edge * fade);
                }
                return new Color(1f, 1f, 1f, a);
            });
        }

        public static Texture2D Dot(string path) => Make(path, 4, 4, FilterMode.Point, (x, y, w, h) => Color.white);

        /// <summary>Chim 2 khung (16×8 mỗi khung): cánh vỗ lên / dang ngang, màu #2a1e3a.</summary>
        public static Texture2D Bird(string path)
        {
            var ink = new Color32(0x2a, 0x1e, 0x3a, 0xff);
            return Make(path, 32, 8, FilterMode.Point, (x, y, w, h) =>
            {
                int frame = x / 16, fx = x % 16, fy = h - 1 - y; // fy: 0 ở trên
                int dist = Mathf.Abs(fx - 7);
                if (dist > 6) return Color.clear;
                int wingY = frame == 0 ? 1 + dist / 2 : 4 - dist / 3;
                bool body = fx >= 6 && fx <= 8 && fy == 4;
                return fy == wingY || body ? (Color)ink : Color.clear;
            });
        }

        delegate Color Pixel(int x, int y, int w, int h);

        static Texture2D Make(string path, int w, int h, FilterMode filter, Pixel pixel)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = pixel(x, y, w, h);
            tex.SetPixels(px);
            tex.Apply();
            byte[] bytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            if (!File.Exists(path) || !SameBytes(File.ReadAllBytes(path), bytes))
            {
                File.WriteAllBytes(path, bytes);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            return WorldManifestImporter.ConfigureTexture(path, TextureWrapMode.Clamp, TextureWrapMode.Clamp, filter);
        }

        static bool SameBytes(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }
    }
}
