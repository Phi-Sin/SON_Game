using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Player
{
    /// <summary>Môi trường quanh SON ở một bước vật lý: nước (mặt nước, dòng chảy), luồng khí nóng.</summary>
    public struct EnvironmentSample
    {
        /// <summary>Tâm SON nằm trong một vùng nước.</summary>
        public bool InWater;
        /// <summary>Độ cao mặt nước (vùng nước cao nhất chứa SON).</summary>
        public float WaterSurfaceY;
        /// <summary>Tổng vận tốc dòng chảy (u/s) đẩy SON khi bơi.</summary>
        public Vector2 Current;
        /// <summary>Gia tốc đẩy lên của luồng khí nóng (u/s²), chỉ tác dụng khi đang lướt.</summary>
        public float Updraft;
        /// <summary>Lực đẩy ngang/dọc cộng thẳng vào vận tốc (u/s): xung từ trường. Va tường vẫn dừng.</summary>
        public Vector2 Push;

        public static EnvironmentSample None => new EnvironmentSample { WaterSurfaceY = float.NegativeInfinity };
    }

    /// <summary>
    /// Vùng môi trường đặt trong màn (P3-04, P3-05): vùng nước, luồng khí nóng... Bộ điều khiển SON gọi
    /// <see cref="Sample"/> mỗi bước FixedUpdate rồi đưa kết quả cho <see cref="PlayerMotor.SetEnvironment"/>.
    /// Không cấp phát bộ nhớ mỗi bước.
    /// </summary>
    [NoAutoStaticsCleanup] // danh sách tự dọn qua OnEnable/OnDisable
    public abstract class EnvironmentVolume : MonoBehaviour
    {
        static readonly List<EnvironmentVolume> s_active = new List<EnvironmentVolume>(16);

        [Tooltip("Vùng tác dụng trên mặt chơi (thế giới, u).")]
        [SerializeField] protected Rect area = new Rect(-4f, -4f, 8f, 4f);

        public Rect Area => area;
        public static IReadOnlyList<EnvironmentVolume> Active => s_active;

        protected virtual void OnEnable() => s_active.Add(this);
        protected virtual void OnDisable() => s_active.Remove(this);

        /// <summary>Góp phần của vùng này khi tâm SON ở <paramref name="center"/>.</summary>
        protected abstract void Contribute(Vector2 center, ref EnvironmentSample s);

        /// <summary>Gộp mọi vùng đang chứa <paramref name="center"/>.</summary>
        public static EnvironmentSample Sample(Vector2 center)
        {
            EnvironmentSample s = EnvironmentSample.None;
            for (int i = 0; i < s_active.Count; i++)
            {
                EnvironmentVolume v = s_active[i];
                if (v.area.Contains(center)) v.Contribute(center, ref s);
            }
            return s;
        }

        protected virtual void OnDrawGizmos()
        {
            Gizmos.color = GizmoColor;
            Gizmos.DrawWireCube(area.center, new Vector3(area.width, area.height, 0.5f));
        }

        protected virtual Color GizmoColor => new Color(0.4f, 0.8f, 1f, 0.8f);
    }
}
