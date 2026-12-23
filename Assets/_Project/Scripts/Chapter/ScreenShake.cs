using Unity.Cinemachine;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Rung màn hình: dịch ống kính sau khi Cinemachine đặt camera. Có thể tắt trong Cài đặt.</summary>
    [DefaultExecutionOrder(500)] // sau CinemachineBrain, trước nền xa
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public class ScreenShake : MonoBehaviour
    {
        static float s_power;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_power = 0f;

        public static bool Enabled { get => PlayerPrefs.GetInt("son.shake", 1) == 1; set => PlayerPrefs.SetInt("son.shake", value ? 1 : 0); }
        bool _enabled = true;
        float _check;

        /// <summary>Thêm rung (u); cộng dồn có trần.</summary>
        public static void Kick(float amount) => s_power = Mathf.Min(1.2f, Mathf.Max(s_power, amount));

        void LateUpdate()
        {
            if (s_power <= 0.001f) return;
            float dt = Time.deltaTime;
            if ((_check -= Time.unscaledDeltaTime) <= 0f) { _check = 1f; _enabled = Enabled; }
            s_power = Mathf.MoveTowards(s_power, 0f, dt * Mathf.Max(0.6f, s_power * 3.2f));
            if (!_enabled || dt <= 0f) return;
            float t = Time.time * 38f;
            transform.position += new Vector3((Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f * s_power, (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * s_power, 0f);
        }
    }
}
