using SON.Combat;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Hang tối của vùng Thổ và đáy sâu của vùng Thủy: trong vùng này màn hình tối đen, chỉ còn quầng sáng quanh SON.
    /// Có cờ <see cref="lit"/> thì đã thắp đèn, quầng sáng rộng ra gấp đôi.
    /// </summary>
    public class DarkZone : MonoBehaviour
    {
        [SerializeField] Rect area;
        [SerializeField] string lit;
        [SerializeField, Range(0f, 1f)] float dark = 0.93f;
        [SerializeField] Color color = new Color(0.02f, 0.015f, 0.03f);
        const int Size = 256;
        const float Unit = 130f;             // tấm che rộng 130 u, đủ cho cả lúc máy quay lùi xa
        static Texture2D s_tex;
        SpriteRenderer _r;
        float _k, _wide;

        public void Configure(Rect r, string litFlag, float darkness, Color c) { area = r; lit = litFlag; dark = darkness; color = c; }
        public Rect Area => area;

        static Texture2D Hole()
        {
            if (s_tex != null) return s_tex;
            s_tex = new Texture2D(Size, Size, TextureFormat.Alpha8, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var a = new byte[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float d = new Vector2(x - Size * 0.5f + 0.5f, y - Size * 0.5f + 0.5f).magnitude / Size;
                    a[y * Size + x] = (byte)(255f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.155f, d)));
                }
            s_tex.LoadRawTextureData(a);
            s_tex.Apply(false, true);
            return s_tex;
        }

        void Awake()
        {
            var g = new GameObject("Dark");
            g.transform.SetParent(transform, false);
            _r = g.AddComponent<SpriteRenderer>();
            _r.sprite = Sprite.Create(Hole(), new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), Size / Unit, 0, SpriteMeshType.FullRect);
            _r.sortingOrder = SortOrder.Foreground - 2;
            _r.enabled = false;
        }

        void LateUpdate()
        {
            PlayerHealth p = PlayerHealth.Current;
            if (p == null) return;
            Vector2 c = p.Center;
            _k = Mathf.MoveTowards(_k, area.Contains(c) ? 1f : 0f, Time.deltaTime * 1.4f);
            _r.enabled = _k > 0.01f;
            if (!_r.enabled) return;
            _wide = Mathf.MoveTowards(_wide, !string.IsNullOrEmpty(lit) && WorldState.Has(lit) ? 1f : 0f, Time.deltaTime * 0.6f);
            _r.transform.position = new Vector3(c.x, c.y + 1f, -1f);
            float s = (1f + 0.02f * Mathf.Sin(Time.time * 7f)) * Mathf.Lerp(1f, 2.1f, _wide);
            _r.transform.localScale = new Vector3(s, s, 1f);
            Color q = color; q.a = _k * Mathf.Lerp(dark, dark * 0.7f, _wide); _r.color = q;
        }
    }
}
