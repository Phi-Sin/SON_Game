using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Bánh răng nền quay chậm theo nấc (giữ cảm giác khung hình pixel).</summary>
    public class Spinner : MonoBehaviour
    {
        [SerializeField] float degreesPerSecond = 12f;
        [SerializeField] float step = 5f;
        Renderer _r;
        public void Configure(float speed) => degreesPerSecond = speed;
        void Awake() => _r = GetComponent<Renderer>();
        void Update()
        {
            if (!_r.isVisible) return;
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Round(Time.time * degreesPerSecond / step) * step);
        }
    }
}
