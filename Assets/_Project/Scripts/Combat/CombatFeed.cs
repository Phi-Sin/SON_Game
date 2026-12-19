using SON.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Combat
{
    public enum FeedKind
    {
        Damage,
        Absorb,
        Recoil,
        Shatter,
        Burn,
        Reaction,
        Heal,
        Shield,
        Spirit,
        /// <summary>Tên kỹ năng / tuyệt kỹ vừa dùng (chữ lớn).</summary>
        Ability,
        /// <summary>Thông báo lớn màu vàng (Đài Hoa Nhụy đã lưu, SON ngã xuống...).</summary>
        Notice,
        /// <summary>Nhặt tài nguyên: Label = tên, Value = số vừa nhận.</summary>
        Pickup,
        /// <summary>Đòn bị khiên chặn / mục tiêu miễn nhiễm (Label).</summary>
        Blocked,
        /// <summary>Không đủ Spirit / Nộ Hoa, hoặc đang hồi chiêu.</summary>
        Denied,
    }

    /// <summary>Một dòng phản hồi chiến đấu (số sát thương, "HẤP THỤ", "KÍCH HỆ PHÁ GIÁP!"...).</summary>
    public struct FeedEntry
    {
        public Vector3 Position;
        public FeedKind Kind;
        public float Value;
        public ElementType Element;
        public ElementRelation Relation;
        public SynergyReaction Reaction;
        public bool Critical;
        public bool BareCore;
        public float Time;
        /// <summary>Chữ có sẵn (tên kỹ năng trong ElementMovesetSO): chỉ giữ tham chiếu, không tạo chuỗi mới.</summary>
        public string Label;
    }

    /// <summary>
    /// Vòng đệm cố định các phản hồi chiến đấu để phần hiển thị (bản giữ chỗ bằng IMGUI, sau này là UI thật + pool ở P2-09) đọc.
    /// Ghi không cấp phát bộ nhớ.
    /// </summary>
    [NoAutoStaticsCleanup] // tự xoá khi vào Play mode
    public static class CombatFeed
    {
        public const int Capacity = 48;
        static readonly FeedEntry[] s_entries = new FeedEntry[Capacity];
        static int s_next;
        static int s_count;

        public static int Count => s_count;

        public static void Push(in FeedEntry e)
        {
            s_entries[s_next] = e;
            s_next = (s_next + 1) % Capacity;
            if (s_count < Capacity) s_count++;
        }

        /// <summary>Dòng thứ <paramref name="i"/> tính từ mới nhất (0) trở về trước.</summary>
        public static ref readonly FeedEntry Get(int i)
        {
            int idx = ((s_next - 1 - i) % Capacity + Capacity) % Capacity;
            return ref s_entries[idx];
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            s_next = 0;
            s_count = 0;
        }
    }
}
