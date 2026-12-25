using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Player
{
    /// <summary>Lý do đang khóa điều khiển SON (nhiều lý do có thể chồng nhau).</summary>
    [Flags]
    public enum ControlLock
    {
        None = 0,
        Dialogue = 1,
        Cutscene = 2,
        Transition = 4,
        Menu = 8,
    }

    /// <summary>Khóa điều khiển chung: hội thoại, cutscene, chuyển khu, menu. Mọi nơi đọc input của SON đều hỏi <see cref="Blocked"/>.</summary>
    [NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public static class PlayerControl
    {
        public static ControlLock Locks { get; private set; }
        public static bool Blocked => Locks != ControlLock.None;

        /// <summary>Đang nói chuyện hoặc xem phân cảnh: SON không nhận đòn.</summary>
        public static bool Protected => (Locks & (ControlLock.Dialogue | ControlLock.Cutscene)) != 0;

        /// <summary>Đạo diễn phân cảnh điều khiển SON thay người chơi trong lúc khóa. Nhảy và lướt chỉ dùng một lần rồi tự tắt.</summary>
        public static MotorInput Script;

        public static void Set(ControlLock reason, bool on) => Locks = on ? Locks | reason : Locks & ~reason;

        public static MotorInput ConsumeScript()
        {
            MotorInput i = Script;
            Script.JumpPressed = Script.DashPressed = false;
            return i;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset() { Locks = ControlLock.None; Script = MotorInput.None; }
    }

    /// <summary>Nền không vững (bệ di động, bệ rơi): đứng trên đó không được ghi nhớ làm chỗ hồi sinh.</summary>
    [NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public static class UnstableGround
    {
        static readonly HashSet<Collider> s_set = new HashSet<Collider>();

        public static void Add(Collider c) { if (c != null) s_set.Add(c); }
        public static void Remove(Collider c) { if (c != null) s_set.Remove(c); }
        public static bool Contains(Collider c) => c != null && s_set.Contains(c);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => s_set.Clear();
    }
}
