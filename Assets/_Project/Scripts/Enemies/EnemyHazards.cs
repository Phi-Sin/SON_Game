using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Enemies
{
    /// <summary>Các vùng chết người của khu đang chơi, để quái đi lại tự do biết đường tránh. Vùng tự ghi tên khi bật và xóa khi tắt.</summary>
    [NoAutoStaticsCleanup] // danh sách tự dọn khi vùng bị tắt
    public static class EnemyHazards
    {
        static readonly List<Rect> s_areas = new List<Rect>(64);

        public static void Add(Rect r) => s_areas.Add(r);
        public static void Remove(Rect r) => s_areas.Remove(r);

        public static bool Contains(Vector2 p)
        {
            for (int i = 0; i < s_areas.Count; i++)
            {
                Rect r = s_areas[i];
                if (p.x > r.xMin - 0.6f && p.x < r.xMax + 0.6f && p.y > r.yMin - 0.6f && p.y < r.yMax + 0.3f) return true;
            }
            return false;
        }
    }
}
