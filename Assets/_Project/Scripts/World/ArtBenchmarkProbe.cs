using System;
using UnityEngine;

namespace SON.World
{
    /// <summary>
    /// P1-16: đo mật độ texel trên màn hình của từng tài sản trong Art Benchmark Scene.
    /// Mọi thứ cùng độ sâu với SON phải ra đúng một số pixel màn hình mỗi texel (1080p: 2 px) — lệch là "mixels".
    /// Bảng chỉ hiện trong Editor và bản build debug.
    /// </summary>
    public class ArtBenchmarkProbe : MonoBehaviour
    {
        [Serializable]
        public struct Item
        {
            public string label;
            public Renderer renderer;
            [Tooltip("Số texel theo chiều ngang của MỘT khung hình gốc (vd. SON 40, khối 1 u = 16).")]
            public int texelsWide;
        }

        [Tooltip("Mật độ chuẩn của mặt chơi (16 PPU).")]
        [Min(1)] public int pixelsPerUnit = 16;
        [Tooltip("Sai lệch cho phép so với mặt chơi.")]
        [Range(0f, 0.2f)] public float tolerance = 0.02f;
        public Item[] items = Array.Empty<Item>();

        GUIStyle _style;
        Camera _cam;

        /// <summary>Pixel màn hình / texel của mặt trước vật (mặt gần camera nhất); 0 nếu không đo được.</summary>
        public static float Measure(Camera cam, Renderer r, int texelsWide, float screenHeightPx)
        {
            if (cam == null || r == null || texelsWide <= 0) return 0f;
            float depth = r.bounds.min.z - cam.transform.position.z;
            float worldPerTexel = r.bounds.size.x / texelsWide;
            return CameraFraming.ScreenPixelsPerTexel(worldPerTexel, depth, cam.fieldOfView, screenHeightPx);
        }

        /// <summary>
        /// Mật độ gốc của tài sản (texel / u) sau khi bỏ phần phóng bù độ sâu (z + D) / D. Phải bằng 16 thì không có "mixels";
        /// khối 3D có mặt trước ở Z = −2 vẫn đúng 16 PPU, chỉ hiện to hơn ~3% vì gần camera hơn (chấp nhận theo spec §9.6).
        /// </summary>
        public static float AuthoredPpu(Renderer r, int texelsWide, float cameraDistance)
        {
            if (r == null || texelsWide <= 0) return 0f;
            float k = WorldManifest.DepthScale(r.bounds.center.z, cameraDistance);
            if (r is MeshRenderer && r.bounds.size.z > 0.01f) k = 1f; // khối 3D: kích thước thật, không phóng theo độ sâu
            return texelsWide / (r.bounds.size.x / k);
        }

        /// <summary>Pixel màn hình / texel chuẩn ở mặt chơi Z = 0.</summary>
        public float Reference(Camera cam, float screenHeightPx) => cam == null ? 0f
            : CameraFraming.ScreenPixelsPerTexel(1f / pixelsPerUnit, -cam.transform.position.z, cam.fieldOfView, screenHeightPx);

        void OnGUI()
        {
            if (!(Application.isEditor || Debug.isDebugBuild)) return;
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 15, richText = true };
                _style.padding = new RectOffset(10, 10, 8, 8);
            }

            float h = Screen.height;
            float reference = Reference(_cam, h);
            var sb = new System.Text.StringBuilder(512);
            sb.Append("<b>ART BENCHMARK — 16 PPU</b>  (màn hình ").Append(Screen.width).Append('×').Append(Screen.height)
                .Append(", chuẩn ").Append(reference.ToString("0.00")).Append(" px/texel)\n");
            foreach (var it in items)
            {
                float v = Measure(_cam, it.renderer, it.texelsWide, h);
                float ppu = AuthoredPpu(it.renderer, it.texelsWide, -_cam.transform.position.z);
                bool ok = Mathf.Abs(ppu / pixelsPerUnit - 1f) <= tolerance;
                sb.Append(ok ? "<color=#9be37a>✓</color> " : "<color=#ff7a6a>✗ mixel</color> ")
                    .Append(it.label).Append(": ").Append(ppu.ToString("0.0")).Append(" PPU · ")
                    .Append(v.ToString("0.00")).Append(" px/texel\n");
            }
            GUI.Box(new Rect(Screen.width - 576, 16, 560, 38 + items.Length * 21), sb.ToString(), _style);
        }
    }
}
