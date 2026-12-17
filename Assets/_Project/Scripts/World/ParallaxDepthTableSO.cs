using UnityEngine;

namespace SON.World
{
    /// <summary>Các tầng chiều sâu của thế giới 2.5D (spec §8.2).</summary>
    public enum ParallaxGroup
    {
        Sky,
        Clouds,
        Far,
        Mid,
        Valley,
        Midwall,
        Nearwall,
    }

    /// <summary>
    /// Bảng trục Z và hệ số parallax theo spec §8.2. Camera phối cảnh đã tự tạo parallax theo độ sâu;
    /// <see cref="cameraFollow"/> chỉnh thêm: 1 = dính vào camera (bầu trời), dương nhỏ = trôi chậm hơn (xa hơn),
    /// âm = trôi nhanh hơn (tiền cảnh gần ống kính).
    /// </summary>
    [CreateAssetMenu(menuName = "SON/World/Parallax Depth Table", fileName = "ParallaxDepthTable")]
    public class ParallaxDepthTableSO : ScriptableObject
    {
        [System.Serializable]
        public struct Entry
        {
            public ParallaxGroup group;
            [Tooltip("Trục Z (u). SON đứng ở Z = 0, camera ở −Z.")]
            public float z;
            [Tooltip("Phần chuyển động ngang của camera mà tầng này đi theo.")]
            public float cameraFollow;
            [Tooltip("Phần chuyển động dọc của camera mà tầng này đi theo (1 = luôn giữ nguyên chỗ trên màn hình).")]
            public float verticalFollow;
            [Tooltip("Trôi ngang liên tục (u/s), vd. mây.")]
            public float driftSpeed;
        }

        public Entry[] entries =
        {
            new Entry { group = ParallaxGroup.Sky, z = 120f, cameraFollow = 1f, verticalFollow = 1f },
            new Entry { group = ParallaxGroup.Clouds, z = 95f, cameraFollow = 0.015f, verticalFollow = 0.6f, driftSpeed = 0.6f },
            new Entry { group = ParallaxGroup.Far, z = 65f, cameraFollow = 0.03f, verticalFollow = 0.4f },
            new Entry { group = ParallaxGroup.Mid, z = 35f, cameraFollow = 0.06f, verticalFollow = 0.3f },
            new Entry { group = ParallaxGroup.Valley, z = 15f, cameraFollow = 0.09f, verticalFollow = 0.2f },
            new Entry { group = ParallaxGroup.Midwall, z = 0f, cameraFollow = 0f },
            new Entry { group = ParallaxGroup.Nearwall, z = -8f, cameraFollow = -0.28f, verticalFollow = 1f },
        };

        public bool TryGet(ParallaxGroup group, out Entry entry)
        {
            for (int i = 0; i < entries.Length; i++)
                if (entries[i].group == group) { entry = entries[i]; return true; }
            entry = default;
            return false;
        }
    }
}
