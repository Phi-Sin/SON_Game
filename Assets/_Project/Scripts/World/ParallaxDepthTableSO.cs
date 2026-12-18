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
    /// Bảng trục Z và hệ số parallax theo spec §8.2.
    /// <see cref="Entry.parallax"/> là tốc độ trôi trên màn hình so với mặt chơi (Z = 0): 0 = đứng yên như bầu trời,
    /// 0.03 = trôi bằng 3% (núi xa), 1 = trôi cùng mặt chơi, &gt; 1 = trôi nhanh hơn (tiền cảnh).
    /// Camera phối cảnh đã tự tạo một phần parallax theo Z; phần còn lại do <see cref="Parallax3DAdapter"/> bù.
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
            [Tooltip("Tốc độ trôi ngang trên màn hình so với mặt chơi (spec §8.2).")]
            public float parallax;
            [Tooltip("Tốc độ trôi dọc trên màn hình so với mặt chơi.")]
            public float verticalParallax;
            [Tooltip("Gắn chặt vào thế giới (không bù), vd. vách trang trí phía sau mặt chơi.")]
            public bool fixedInWorld;
        }

        [Tooltip("Khoảng cách camera tới mặt chơi Z = 0 khi dựng tranh (u). 63 u với FOV 30° = khung 960×540 @ 16 PPU.")]
        [Min(1f)] public float referenceCameraDistance = 63f;

        public Entry[] entries =
        {
            new Entry { group = ParallaxGroup.Sky, z = 120f, parallax = 0f, verticalParallax = 0f },
            new Entry { group = ParallaxGroup.Clouds, z = 95f, parallax = 0.015f, verticalParallax = 0.015f },
            new Entry { group = ParallaxGroup.Far, z = 65f, parallax = 0.03f, verticalParallax = 0.03f },
            new Entry { group = ParallaxGroup.Mid, z = 35f, parallax = 0.06f, verticalParallax = 0.06f },
            new Entry { group = ParallaxGroup.Valley, z = 15f, parallax = 0.09f, verticalParallax = 0.09f },
            new Entry { group = ParallaxGroup.Midwall, z = 6f, fixedInWorld = true },
            new Entry { group = ParallaxGroup.Nearwall, z = -8f, parallax = 1.28f, verticalParallax = 1.28f },
        };

        public bool TryGet(ParallaxGroup group, out Entry entry)
        {
            for (int i = 0; i < entries.Length; i++)
                if (entries[i].group == group) { entry = entries[i]; return true; }
            entry = default;
            return false;
        }

        /// <summary>
        /// Phần chuyển động camera mà tầng phải đi theo để trên màn hình nó trôi đúng <paramref name="screenParallax"/>:
        /// f = 1 − s · (z + D) / D. Trả 1 khi s = 0 (dính camera), âm khi tầng phải trôi ngược (tiền cảnh).
        /// </summary>
        public static float CameraFollow(float screenParallax, float z, float cameraDistance) =>
            1f - screenParallax * WorldManifest.DepthScale(z, cameraDistance);

        public Vector2 CameraFollow(in Entry e)
        {
            if (e.fixedInWorld) return Vector2.zero;
            return new Vector2(CameraFollow(e.parallax, e.z, referenceCameraDistance),
                CameraFollow(e.verticalParallax, e.z, referenceCameraDistance));
        }
    }
}
