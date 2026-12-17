using Unity.Scripting.LifecycleManagement;

namespace SON.Core
{
    /// <summary>Hitstop service (P1-09): gọi <see cref="Light"/> / <see cref="Heavy"/> khi đòn trúng.</summary>
    [NoAutoStaticsCleanup] // TimeScaleDriver cấu hình lại mỗi lần vào Play mode
    public static class HitstopService
    {
        static HitstopTuningSO _tuning;

        public static bool IsConfigured => _tuning != null;

        public static void Configure(HitstopTuningSO tuning) => _tuning = tuning;

        /// <summary>Đòn thường: 35 ms.</summary>
        public static void Light()
        {
            if (_tuning != null) TimeScaleService.Hitstop(_tuning.light);
        }

        /// <summary>Kích Hệ Phá Giáp: 85 ms.</summary>
        public static void Heavy()
        {
            if (_tuning != null) TimeScaleService.Hitstop(_tuning.heavy);
        }
    }
}
