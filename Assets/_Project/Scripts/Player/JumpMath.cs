using UnityEngine;

namespace SON.Player
{
    /// <summary>Công thức nhảy dạng đóng, để thông số trong MovementTuningSO cho ra đúng độ cao spec.</summary>
    public static class JumpMath
    {
        /// <summary>g = 2h / t² (h: độ cao, t: thời gian lên đỉnh).</summary>
        public static float Gravity(float height, float timeToApex) => 2f * height / (timeToApex * timeToApex);

        /// <summary>
        /// Vận tốc bật để đạt độ cao <paramref name="height"/> khi trọng lực giảm
        /// <paramref name="apexReduction"/> trong vùng |v| &lt; <paramref name="apexThreshold"/>.
        /// Đoạn ngoài vùng: (v0² − a²) / 2g; đoạn trong vùng: a² / (2g(1 − r)).
        /// ⇒ v0² = 2gh + a² − a² / (1 − r).
        /// </summary>
        public static float LaunchVelocity(float height, float gravity, float apexThreshold, float apexReduction)
        {
            float a2 = apexThreshold * apexThreshold;
            float hangScale = 1f - apexReduction;
            float apexOnlyHeight = a2 / (2f * gravity * hangScale);
            if (height <= apexOnlyHeight)
                return Mathf.Sqrt(2f * gravity * hangScale * height); // cả cú nhảy nằm trong vùng đỉnh
            return Mathf.Sqrt(2f * gravity * height + a2 - a2 / hangScale);
        }
    }
}
