using UnityEngine;

namespace SON.World
{
    /// <summary>Đánh dấu một tầng nền để <see cref="Parallax3DAdapter"/> đặt đúng trục Z và cho trôi theo camera.</summary>
    public class ParallaxLayer : MonoBehaviour
    {
        public ParallaxGroup group = ParallaxGroup.Far;
        [Tooltip("Độ dài một vòng trôi (u) để mây trôi vô tận rồi quay lại; 0 = không lặp.")]
        [Min(0f)] public float driftWrap = 0f;

        [System.NonSerialized] public Vector3 anchor;
        [System.NonSerialized] public float drift;
    }
}
