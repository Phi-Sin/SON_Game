using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Core
{
    /// <summary>
    /// Nơi duy nhất quyết định Time.timeScale: gộp hitstop (đóng băng 0) và slow-motion
    /// (Tidal Bash, bánh xe Ngũ Hành). Hitstop đếm theo thời gian thực nên không bị chính nó làm chậm.
    /// Logic thuần, <see cref="TimeScaleDriver"/> áp kết quả vào Unity mỗi khung hình. Không cấp phát bộ nhớ.
    /// </summary>
    [NoAutoStaticsCleanup] // tự đặt lại bằng Reset() khi vào Play mode
    public static class TimeScaleService
    {
        static float _slowMotion = 1f;
        static float _hitstopRemaining;

        /// <summary>Tỉ lệ thời gian nên dùng lúc này.</summary>
        public static float Current => Paused || _hitstopRemaining > 0f ? 0f : _slowMotion;
        /// <summary>Tạm dừng game (menu, màn chuyển khu). Không đụng tới slow-motion đang chạy.</summary>
        public static bool Paused { get; set; }
        public static float SlowMotion => _slowMotion;
        public static bool InHitstop => _hitstopRemaining > 0f;
        public static float HitstopRemaining => _hitstopRemaining;

        /// <summary>Làm chậm thời gian (0.15 = chậm 85%). Gọi <see cref="ClearSlowMotion"/> để trả lại.</summary>
        public static void SetSlowMotion(float scale) => _slowMotion = Mathf.Clamp(scale, 0.01f, 1f);

        public static void ClearSlowMotion() => _slowMotion = 1f;

        /// <summary>Khựng hình trong <paramref name="seconds"/> giây thực. Hai lần chồng nhau thì lấy lần dài hơn.</summary>
        public static void Hitstop(float seconds)
        {
            if (seconds > _hitstopRemaining) _hitstopRemaining = seconds;
        }

        /// <summary>Gọi mỗi khung hình với thời gian thực đã trôi qua; trả về tỉ lệ thời gian mới.</summary>
        public static float Tick(float unscaledDeltaTime)
        {
            if (!Paused && _hitstopRemaining > 0f) _hitstopRemaining = Mathf.Max(0f, _hitstopRemaining - unscaledDeltaTime);
            return Current;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            _slowMotion = 1f;
            _hitstopRemaining = 0f;
            Paused = false;
        }
    }
}
