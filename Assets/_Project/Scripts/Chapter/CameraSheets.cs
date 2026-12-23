using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Các tấm luôn che kín khung hình ở độ sâu riêng (khối đất, tường, sương, tia sáng): shader vẽ theo toạ độ thế giới nên tấm chỉ việc bám camera.</summary>
    [DefaultExecutionOrder(600)] // sau CinemachineBrain
    public class CameraSheets : MonoBehaviour
    {
        [SerializeField] Renderer[] sheets;
        [SerializeField] float[] depths;
        Camera _cam;

        public void Configure(Renderer[] r, float[] z) { sheets = r; depths = z; }

        void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            Vector3 c = _cam.transform.position;
            float tan = Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            for (int i = 0; i < sheets.Length; i++)
            {
                Renderer r = sheets[i];
                if (r == null || !r.enabled) continue;
                float h = 2.04f * (depths[i] - c.z) * tan;
                Transform t = r.transform;
                t.position = new Vector3(c.x, c.y, depths[i]);
                t.localScale = new Vector3(h * _cam.aspect, h, 1f);
            }
        }
    }
}
