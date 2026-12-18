using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.VFX
{
    /// <summary>
    /// Số sát thương bằng chữ pixel, có pool (P2-09): bật ra, nảy nhẹ, bay lên rồi mờ dần. Không cấp phát khi chạy:
    /// chữ số tách bằng phép chia nguyên, mỗi số dùng tối đa <see cref="MaxGlyphs"/> SpriteRenderer có sẵn.
    /// </summary>
    [NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public static class DamageNumbers
    {
        public const int Prewarm = 32;
        public const int MaxGlyphs = 6;
        internal const float Life = 0.85f;
        internal const float PixelsPerUnit = 16f;

        static readonly Stack<DamageNumberView> s_free = new Stack<DamageNumberView>(Prewarm);
        static Transform s_root;
        static PixelDigitsSO s_font;
        static Material s_material;
        static int s_created;

        public static int Created => s_created;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_free.Clear();
            s_root = null;
            s_font = null;
            s_material = null;
            s_created = 0;
        }

        public static void Configure(PixelDigitsSO font, Material material)
        {
            s_font = font;
            s_material = material;
        }

        /// <summary>
        /// Hiện số <paramref name="value"/> (làm tròn) tại <paramref name="position"/>. <paramref name="prefix"/>: '+', '-' hoặc '\0'.
        /// Đòn chí mạng to gấp rưỡi và có dấu '!'.
        /// </summary>
        public static void Spawn(Vector3 position, float value, Color color, bool critical = false, char prefix = '\0')
        {
            if (s_font == null) return;
            int v = Mathf.RoundToInt(value);
            if (v <= 0 && prefix != '+') return;
            if (s_root == null)
            {
                var go = new GameObject("[DamageNumbers]");
                Object.DontDestroyOnLoad(go);
                s_root = go.transform;
                for (int i = 0; i < Prewarm; i++) s_free.Push(Create());
            }
            DamageNumberView n = s_free.Count > 0 ? s_free.Pop() : Create();
            n.Show(s_font, position, v, color, critical, prefix);
        }

        static DamageNumberView Create()
        {
            var go = new GameObject("DamageNumber");
            go.SetActive(false);
            go.transform.SetParent(s_root, false);
            var n = go.AddComponent<DamageNumberView>();
            n.Build(s_material);
            s_created++;
            return n;
        }

        internal static void Return(DamageNumberView n)
        {
            if (s_root != null) s_free.Push(n);
        }
    }
}
