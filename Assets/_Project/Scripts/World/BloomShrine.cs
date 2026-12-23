using SON.Combat;
using SON.VFX;
using UnityEngine;

namespace SON.World
{
    /// <summary>
    /// Đài Hoa Nhụy (spec §7.3), bản cơ chế cho GĐ2: SON bước vào vùng của đài thì đài thành điểm hồi sinh,
    /// hồi đầy máu + Spirit. Lưu game, nạp Bình Nhựa Hoa và dịch chuyển nhanh làm ở P4 (SaveSystem).
    /// Chỉ hồi lại khi SON rời vùng rồi quay vào.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // dọn ở SubsystemRegistration
    public class BloomShrine : MonoBehaviour
    {
        [SerializeField] string shrineId = "shrine";
        [Tooltip("Vùng chạm (rộng × cao, u), gốc ở chân đài.")]
        [SerializeField] Vector2 size = new Vector2(3f, 4f);
        [Tooltip("Hiệu ứng nở hoa khi chạm (pixelfx).")]
        [SerializeField] VfxClipSO bloomVfx;
        [Tooltip("Hình giữ chỗ: sáng lên khi là đài đang dùng.")]
        [SerializeField] Renderer glow;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color Idle = new Color(0.55f, 0.53f, 0.78f);   // #8b86c6 sương tím
        static readonly Color Lit = new Color(0.96f, 0.55f, 0.75f);    // #f48cbf hoa kháng thể
        MaterialPropertyBlock _block;
        bool _inside;

        /// <summary>Đài đang dùng làm điểm hồi sinh (đài chạm gần nhất).</summary>
        public static BloomShrine Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Current = null; Activated = null; }

        /// <summary>Đặt lại điểm hồi sinh (nạp save, về menu).</summary>
        public static void SetCurrent(BloomShrine s) => Current = s;

        /// <summary>SON vừa chạm một đài (hồi đầy, thành điểm hồi sinh).</summary>
        public static event System.Action<BloomShrine> Activated;

        public string Id => shrineId;
        public Vector3 RespawnPosition => transform.position;
        public Rect Area => new Rect((Vector2)transform.position - new Vector2(size.x * 0.5f, 0f), size);

        public void Configure(string id, Vector2 areaSize, VfxClipSO vfx, Renderer glowRenderer)
        {
            shrineId = id;
            size = areaSize;
            bloomVfx = vfx;
            glow = glowRenderer;
        }

        void OnDestroy() { if (Current == this) Current = null; }

        void Update()
        {
            PlayerHealth p = PlayerHealth.Current;
            bool inside = p != null && !p.IsDead && Area.Overlaps(p.Hurtbox);
            if (inside && !_inside) Activate(p);
            _inside = inside;
            Tint();
        }

        /// <summary>Thành điểm hồi sinh và hồi đầy cho <paramref name="p"/>.</summary>
        public void Activate(PlayerHealth p)
        {
            bool fresh = Current != this;
            Current = this;
            p.Vitals.RestoreAll();
            if (bloomVfx != null) VfxPool.Play(bloomVfx, transform.position);
            Activated?.Invoke(this);
            CombatFeed.Push(new FeedEntry
            {
                Position = transform.position + Vector3.up * 4.5f, Kind = FeedKind.Notice,
                Label = fresh ? "Đài Hoa Nhụy — điểm hồi sinh" : "Đài Hoa Nhụy — hồi đầy", Time = Time.time,
            });
        }

        void Tint()
        {
            if (glow == null) return;
            _block ??= new MaterialPropertyBlock();
            Color c = Current == this ? Color.Lerp(Lit, Color.white, 0.15f + 0.15f * Mathf.Sin(Time.time * 3f)) : Idle;
            _block.SetColor(BaseColorId, c);
            glow.SetPropertyBlock(_block);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Lit;
            Rect a = Area;
            Gizmos.DrawWireCube(new Vector3(a.center.x, a.center.y, 0f), new Vector3(a.width, a.height, 0.2f));
        }
    }
}
