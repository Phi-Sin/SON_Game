using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Hạt bụi, tàn lửa, cánh hoa bay quanh khung hình: hệ hạt đi theo camera, hạt ở lại trong thế giới.</summary>
    [DefaultExecutionOrder(600)]
    public class CameraFollower : MonoBehaviour
    {
        [SerializeField] Vector3 offset;
        Camera _cam;
        public void Configure(Vector3 o) => offset = o;

        void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            Vector3 c = _cam.transform.position;
            transform.position = new Vector3(c.x + offset.x, c.y + offset.y, offset.z);
        }
    }
}
