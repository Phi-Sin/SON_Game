using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.VFX
{
    /// <summary>
    /// Pool chung cho mọi hiệu ứng khung hình (P2-09). Tạo sẵn <see cref="Prewarm"/> SpriteRenderer, khi thiếu mới tạo thêm;
    /// sau lúc khởi động không cấp phát bộ nhớ. Hiệu ứng nằm trên mặt chơi, nhích về phía camera để vẽ đè nhân vật.
    /// </summary>
    [NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public static class VfxPool
    {
        public const int Prewarm = 48;
        /// <summary>Nhích về phía camera so với mặt chơi (Z = 0) để hiệu ứng vẽ trước nhân vật.</summary>
        public const float FrontZ = -0.8f;

        static readonly Stack<VfxPlayer> s_free = new Stack<VfxPlayer>(Prewarm);
        static Transform s_root;
        static Material s_material;
        static int s_created;

        public static int Created => s_created;
        public static int Free => s_free.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_free.Clear();
            s_root = null;
            s_material = null;
            s_created = 0;
        }

        /// <summary>Vật liệu cho mọi sprite hiệu ứng (unlit, nearest). Gọi trước lần phát đầu tiên.</summary>
        public static void Configure(Material spriteMaterial)
        {
            if (spriteMaterial == null || s_material == spriteMaterial) return;
            s_material = spriteMaterial;
            EnsureRoot();
            foreach (Transform child in s_root)
                child.GetComponent<SpriteRenderer>().sharedMaterial = spriteMaterial;
        }

        static void EnsureRoot()
        {
            if (s_root != null) return;
            var go = new GameObject("[VfxPool]");
            Object.DontDestroyOnLoad(go);
            s_root = go.transform;
            for (int i = 0; i < Prewarm; i++) s_free.Push(Create());
        }

        static VfxPlayer Create()
        {
            var go = new GameObject("Vfx");
            go.SetActive(false);
            go.transform.SetParent(s_root, false);
            var r = go.AddComponent<SpriteRenderer>();
            if (s_material != null) r.sharedMaterial = s_material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            s_created++;
            return go.AddComponent<VfxPlayer>();
        }

        /// <summary>
        /// Phát <paramref name="clip"/> với gốc tại <paramref name="position"/> (trên mặt chơi; Z được đặt ra trước).
        /// <paramref name="flip"/> = quay sang trái. Hiệu ứng lặp chạy tới <paramref name="loopDuration"/> giây (0 = tới khi Stop).
        /// <paramref name="follow"/>: bám theo một đối tượng (giữ nguyên độ lệch lúc bắt đầu).
        /// </summary>
        public static VfxHandle Play(VfxClipSO clip, Vector3 position, bool flip = false, float loopDuration = 0f,
            Transform follow = null, int sortingOrder = 0)
            => Play(clip, position, flip, loopDuration, follow, Color.white, sortingOrder);

        public static VfxHandle Play(VfxClipSO clip, Vector3 position, bool flip, float loopDuration, Transform follow, Color tint, int sortingOrder)
        {
            if (clip == null || clip.frames == null || clip.frames.Length == 0) return default;
            EnsureRoot();
            VfxPlayer p = s_free.Count > 0 ? s_free.Pop() : Create();
            position.z = FrontZ;
            p.Begin(clip, position, flip, loopDuration, follow, tint, sortingOrder);
            return new VfxHandle(p);
        }

        internal static void Return(VfxPlayer p)
        {
            if (s_root == null || p == null) return;
            s_free.Push(p);
        }
    }
}
