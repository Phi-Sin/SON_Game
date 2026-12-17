using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.World
{
    /// <summary>
    /// Điểm ngắm cảnh (P1-12, spec §8.1): SON đi vào vùng này thì camera lùi về −Z
    /// để mở rộng tầm nhìn 25–35%.
    /// </summary>
    [NoAutoStaticsCleanup] // danh sách tự dọn qua OnEnable/OnDisable
    public class VistaZoneTrigger : MonoBehaviour
    {
        static readonly List<VistaZoneTrigger> s_active = new List<VistaZoneTrigger>(16);

        [Tooltip("Vùng kích hoạt trong không gian thế giới (x, y, rộng, cao).")]
        [SerializeField] Rect bounds = new Rect(-10f, -2f, 20f, 20f);
        [Tooltip("Mở rộng tầm nhìn thêm bao nhiêu (spec: 0.25–0.35).")]
        [SerializeField, Range(0.25f, 0.35f)] float zoomOut = 0.3f;

        public static IReadOnlyList<VistaZoneTrigger> Active => s_active;
        public Rect Bounds => bounds;
        public float ZoomOut => zoomOut;

        public void Configure(Rect r, float zoom)
        {
            bounds = r;
            zoomOut = Mathf.Clamp(zoom, 0.25f, 0.35f);
        }

        /// <summary>Mức lùi camera lớn nhất của các vùng chứa điểm <paramref name="p"/> (0 nếu không có).</summary>
        public static float ZoomAt(Vector2 p)
        {
            float zoom = 0f;
            for (int i = 0; i < s_active.Count; i++)
                if (s_active[i].bounds.Contains(p) && s_active[i].zoomOut > zoom) zoom = s_active[i].zoomOut;
            return zoom;
        }

        void OnEnable() => s_active.Add(this);
        void OnDisable() => s_active.Remove(this);

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.56f, 0.9f, 1f, 0.8f);
            Gizmos.DrawWireCube(new Vector3(bounds.center.x, bounds.center.y, 0f), new Vector3(bounds.width, bounds.height, 0.1f));
        }
    }
}
