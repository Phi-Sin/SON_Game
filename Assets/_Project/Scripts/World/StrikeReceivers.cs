using System.Collections.Generic;
using SON.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.World
{
    /// <summary>Vật nhận đòn đánh của SON mà không phải quái (thùng, lõi lò của boss...).</summary>
    public interface IStrikeReceiver
    {
        Rect StrikeBounds { get; }
        void Struck(ElementType element, Rect area);
        /// <summary>Chặn được đạn. Đồ trang trí (dây leo, bánh răng, đèn) chỉ rung khi đạn bay qua.</summary>
        bool StopsShots => true;
    }

    /// <summary>Danh sách vật nhận đòn đang bật trong scene.</summary>
    [NoAutoStaticsCleanup] // danh sách tự dọn qua OnEnable/OnDisable của từng vật
    public static class StrikeReceivers
    {
        static readonly List<IStrikeReceiver> s_all = new List<IStrikeReceiver>(32);
        public static void Add(IStrikeReceiver r) { if (!s_all.Contains(r)) s_all.Add(r); }
        public static void Remove(IStrikeReceiver r) => s_all.Remove(r);

        /// <summary>Trả về số vật trúng đòn có chặn đạn.</summary>
        public static int Strike(Rect area, ElementType e)
        {
            int n = 0;
            for (int i = s_all.Count - 1; i >= 0; i--)
                if (i < s_all.Count && s_all[i].StrikeBounds.Overlaps(area)) { if (s_all[i].StopsShots) n++; s_all[i].Struck(e, area); }
            return n;
        }
    }
}
