using System;
using UnityEngine;

namespace SON.World
{
    /// <summary>
    /// Dữ liệu <c>manifest.json</c> v2 của bộ tranh toàn cảnh (sinh bởi <c>tools/son-art</c>, spec §8.2, §9.4).
    /// Toạ độ theo pixel gốc, (0,0) ở góc trên-trái; <c>depth</c> là hệ số parallax; <c>after</c> = vẽ ngay sau lớp đó.
    /// </summary>
    [Serializable]
    public class WorldManifest
    {
        public string name;
        public int version;
        public int[] size = { 960, 540 };
        public int pixelsPerUnit = 16;
        public Point sun;
        public Point hero;
        public Point focus;
        public Layer[] layers = Array.Empty<Layer>();
        public Animation[] animations = Array.Empty<Animation>();
        public Light[] lights = Array.Empty<Light>();
        public Rays rays;
        public Emitter[] emitters = Array.Empty<Emitter>();
        public Sheet flower;

        public int Width => size != null && size.Length > 0 ? size[0] : 960;
        public int Height => size != null && size.Length > 1 ? size[1] : 540;

        [Serializable] public struct Point { public float x, y; }

        [Serializable]
        public class Layer
        {
            public string name;
            public string src;
            public string group;
            public float depth;
            [Tooltip("Số giây trôi hết một vòng ngang (0 = không trôi).")]
            public float drift;
        }

        [Serializable]
        public class Animation
        {
            public string name;
            public string src;
            public float x, y, w, h;
            public int frames = 1;
            public float fps = 1f;
            public string after;
        }

        [Serializable]
        public class Light
        {
            public string name;
            public float x, y;
            [Tooltip("Đường kính quầng sáng = size × chiều rộng tranh.")]
            public float size;
            public string color;
            public float alpha;
            public string anim;
            public string after;
        }

        [Serializable] public class Rays { public float x, y; public string after; }

        [Serializable]
        public class Emitter
        {
            public string kind;
            public float x, y, w, h;
            public int count;
            public string after;
        }

        [Serializable]
        public class Sheet
        {
            public string src;
            public float w, h;
            public int frames = 1;
            public float fps = 1f;
        }

        public static WorldManifest Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentException("manifest.json rỗng");
            var m = JsonUtility.FromJson<WorldManifest>(json);
            if (m == null || m.layers == null || m.layers.Length == 0)
                throw new FormatException("manifest.json không có lớp nào (layers)");
            if (m.version < 2) throw new FormatException($"Chỉ hỗ trợ manifest v2 trở lên, file là v{m.version}");
            return m;
        }

        public int LayerIndex(string layerName)
        {
            for (int i = 0; i < layers.Length; i++)
                if (layers[i].name == layerName) return i;
            return -1;
        }

        /// <summary>Tên lớp trong manifest → tầng Z của spec §8.2.</summary>
        public static bool TryMapGroup(string layerName, out ParallaxGroup group)
        {
            switch (layerName)
            {
                case "sky": group = ParallaxGroup.Sky; return true;
                case "clouds": group = ParallaxGroup.Clouds; return true;
                case "far": group = ParallaxGroup.Far; return true;
                case "mid": group = ParallaxGroup.Mid; return true;
                case "valley": group = ParallaxGroup.Valley; return true;
                case "midwall": group = ParallaxGroup.Midwall; return true;
                case "nearwall": group = ParallaxGroup.Nearwall; return true;
                default: group = ParallaxGroup.Far; return false;
            }
        }

        /// <summary>
        /// Điểm pixel (gốc trên-trái) → toạ độ cục bộ (u) quanh tâm khung, trên một tầng ở độ sâu <paramref name="z"/>.
        /// Nhân thêm (z + D) / D để khi camera đứng ở điểm tham chiếu (cách mặt chơi D) thì tranh khớp đúng khung 960×540.
        /// </summary>
        public Vector2 PixelToLocal(float px, float py, float z, float cameraDistance)
        {
            float k = DepthScale(z, cameraDistance);
            float ppu = pixelsPerUnit > 0 ? pixelsPerUnit : 16;
            return new Vector2((px - Width * 0.5f) / ppu * k, (Height * 0.5f - py) / ppu * k);
        }

        /// <summary>Hệ số phóng của tầng ở độ sâu z để giữ đúng kích thước pixel trên màn hình.</summary>
        public static float DepthScale(float z, float cameraDistance) =>
            cameraDistance > 0f ? (z + cameraDistance) / cameraDistance : 1f;

        public static Color ParseColor(string hex, float alpha = 1f)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out Color c)) c = Color.white;
            c.a = alpha;
            return c;
        }
    }
}
