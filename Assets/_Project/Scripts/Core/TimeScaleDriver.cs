using UnityEngine;

namespace SON.Core
{
    /// <summary>
    /// Áp <see cref="TimeScaleService"/> vào Unity mỗi khung hình (đặt trong [Systems] của PersistentCore).
    /// Khi slow-motion, rút ngắn Time.fixedDeltaTime theo tỉ lệ để vật lý vẫn chạy 60 bước/giây thực, mượt khi ngắm Bash.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class TimeScaleDriver : MonoBehaviour
    {
        [SerializeField] HitstopTuningSO hitstopTuning;

        float _baseFixedDeltaTime;

        void Awake()
        {
            _baseFixedDeltaTime = Time.fixedDeltaTime;
            if (hitstopTuning != null) HitstopService.Configure(hitstopTuning);
        }

        void Update()
        {
            float scale = TimeScaleService.Tick(Time.unscaledDeltaTime);
            Time.timeScale = scale;
            if (scale > 0f) Time.fixedDeltaTime = _baseFixedDeltaTime * scale;
        }

        void OnDestroy()
        {
            TimeScaleService.Reset();
            Time.timeScale = 1f;
            Time.fixedDeltaTime = _baseFixedDeltaTime;
        }
    }
}
