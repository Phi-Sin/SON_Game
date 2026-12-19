using System;
using System.Collections.Generic;
using UnityEngine;

namespace SON.Progression
{
    /// <summary>
    /// Túi tài nguyên của SON. Bản thử cho GĐ2 (nhặt đồ rơi từ quái); SaveSystem P4-01 sẽ ghi / đọc các số này.
    /// Không cấp phát khi cộng thêm loại đã có.
    /// </summary>
    [DisallowMultipleComponent]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Current tự dọn qua OnDisable
    public class PlayerInventory : MonoBehaviour
    {
        readonly List<ResourceSO> _kinds = new List<ResourceSO>(16);
        readonly List<int> _counts = new List<int>(16);

        public static PlayerInventory Current { get; private set; }

        /// <summary>(loại, số vừa nhận, tổng mới).</summary>
        public event Action<ResourceSO, int, int> Changed;

        public int KindCount => _kinds.Count;
        public ResourceSO KindAt(int i) => _kinds[i];
        public int CountAt(int i) => _counts[i];

        void OnEnable() => Current = this;
        void OnDisable() { if (Current == this) Current = null; }

        public int Count(ResourceSO r)
        {
            int i = _kinds.IndexOf(r);
            return i >= 0 ? _counts[i] : 0;
        }

        public void Add(ResourceSO r, int amount)
        {
            if (r == null || amount <= 0) return;
            int i = _kinds.IndexOf(r);
            if (i < 0)
            {
                _kinds.Add(r);
                _counts.Add(0);
                i = _kinds.Count - 1;
            }
            _counts[i] += amount;
            Changed?.Invoke(r, amount, _counts[i]);
        }

        /// <summary>Trừ nếu đủ (chế tạo). Trả về false nếu thiếu.</summary>
        public bool Spend(ResourceSO r, int amount)
        {
            int i = _kinds.IndexOf(r);
            if (i < 0 || _counts[i] < amount) return false;
            _counts[i] -= amount;
            Changed?.Invoke(r, -amount, _counts[i]);
            return true;
        }
    }
}
