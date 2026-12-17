using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.World
{
    /// <summary>
    /// Một phòng của bản đồ (P1-11): vùng chữ nhật trên mặt phẳng chơi Z = 0 mà camera không được nhìn ra ngoài.
    /// <see cref="CameraDirector"/> chọn phòng chứa SON và giới hạn camera bằng CinemachineConfiner3D.
    /// </summary>
    [NoAutoStaticsCleanup] // danh sách tự dọn qua OnEnable/OnDisable
    public class CameraRoom : MonoBehaviour
    {
        static readonly List<CameraRoom> s_active = new List<CameraRoom>(32);

        [Tooltip("Biên phòng trong không gian thế giới (x, y, rộng, cao).")]
        [SerializeField] Rect bounds = new Rect(-30f, -5f, 60f, 40f);

        public static IReadOnlyList<CameraRoom> Active => s_active;
        public Rect Bounds => bounds;

        public void SetBounds(Rect r) => bounds = r;

        void OnEnable() => s_active.Add(this);
        void OnDisable() => s_active.Remove(this);

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.83f, 0.42f, 0.8f);
            Gizmos.DrawWireCube(new Vector3(bounds.center.x, bounds.center.y, 0f), new Vector3(bounds.width, bounds.height, 0.1f));
        }
    }
}
