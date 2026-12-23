using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Hai diện mạo của một khu: hoang tàn, và đã hồi sinh sau khi lấy lại Lõi Kim (<see cref="WorldState.Restored"/>):
    /// đổi gạch, nền xa, độ sáng và bật tắt các nhóm vật (cỏ hoa, cây, khung hoa bạc...).
    /// </summary>
    public class AreaLook : MonoBehaviour
    {
        [SerializeField] Renderer[] terrain;
        [SerializeField] Material barren;
        [SerializeField] Material restored;
        [SerializeField] Color barrenTint = Color.white;
        [SerializeField] Color restoredTint = Color.white;
        [SerializeField] GameObject[] barrenOnly;
        [SerializeField] GameObject[] restoredOnly;

        static readonly int TintId = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock _block;
        public bool IsRestored { get; private set; }

        public void Configure(Renderer[] t, Material a, Material b, Color ca, Color cb, GameObject[] off, GameObject[] on)
        {
            terrain = t; barren = a; restored = b; barrenTint = ca; restoredTint = cb; barrenOnly = off; restoredOnly = on;
        }

        void OnEnable()
        {
            WorldState.FlagSet += OnFlag;
            Apply(WorldState.Has(WorldState.Restored));
        }

        void OnDisable() => WorldState.FlagSet -= OnFlag;
        void OnFlag(string f) { if (f == WorldState.Restored) Apply(true); }

        public void Apply(bool on)
        {
            IsRestored = on;
            _block ??= new MaterialPropertyBlock();
            Material m = on && restored != null ? restored : barren;
            _block.SetColor(TintId, on ? restoredTint : barrenTint);
            if (terrain != null)
                foreach (Renderer r in terrain)
                {
                    if (r == null) continue;
                    r.sharedMaterial = m;
                    r.SetPropertyBlock(_block);
                }
            if (barrenOnly != null) foreach (var g in barrenOnly) if (g != null) g.SetActive(!on);
            if (restoredOnly != null) foreach (var g in restoredOnly) if (g != null) g.SetActive(on);
        }
    }
}
