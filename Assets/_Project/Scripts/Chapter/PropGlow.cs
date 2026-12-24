using SON.Combat;
using SON.Core;
using SON.World;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Đèn, nấm, tinh thể, hoa đèn: ngày thường sáng dịu, SON tới gần thì bừng lên và thả đốm sáng; đánh vào thì lóe.</summary>
    public class PropGlow : MonoBehaviour, IStrikeReceiver
    {
        [SerializeField] SpriteRenderer body;
        [SerializeField] SpriteRenderer[] glows = System.Array.Empty<SpriteRenderer>();
        [SerializeField] Vector2 size = new Vector2(3f, 3f);
        [SerializeField] float reach = 6.5f;
        [Tooltip("Độ sáng lúc nghỉ và lúc bừng lên, nhân với màu gốc của quầng sáng.")]
        [SerializeField] float idle = 0.5f, awake = 1.35f;
        [SerializeField] Color color = Color.white;
        Color[] _c;
        Vector3[] _s;
        float _k, _flash, _nextMote, _phase;
        bool _near;
        MaterialPropertyBlock _mpb;
        static readonly int FlashId = Shader.PropertyToID("_Flash");

        public bool StopsShots => false;
        public Rect StrikeBounds => new Rect((Vector2)transform.position - new Vector2(size.x * 0.5f, 0f), size);
        /// <summary>0 = nghỉ, 1 = bừng sáng hẳn.</summary>
        public float Level => _k;

        public void Configure(SpriteRenderer b, SpriteRenderer[] g, Vector2 s, Color c) { body = b; glows = g; size = s; color = c; }

        void Awake()
        {
            _c = new Color[glows.Length];
            _s = new Vector3[glows.Length];
            for (int i = 0; i < glows.Length; i++) { _c[i] = glows[i].color; _s[i] = glows[i].transform.localScale; }
            _phase = transform.position.x * 1.3f;
            _mpb = new MaterialPropertyBlock();
        }

        void OnEnable() => StrikeReceivers.Add(this);
        void OnDisable() => StrikeReceivers.Remove(this);

        public void Struck(ElementType e, Rect area)
        {
            _flash = 1f;
            if (PropFx.Current != null) PropFx.Current.Spark(StrikeBounds.center, color, 18, 6f, size.x * 0.3f);
            AudioDirector.PlayAt("prop_chime", transform.position);
        }

        void Update()
        {
            if (body != null && !body.isVisible && _flash <= 0f) return;
            PlayerHealth p = PlayerHealth.Current;
            bool near = false;
            if (p != null)
            {
                Vector2 d = p.Center - StrikeBounds.center;
                near = d.sqrMagnitude < (reach + size.x * 0.5f) * (reach + size.x * 0.5f);
            }
            if (near && !_near && _k < 0.3f) AudioDirector.PlayAt("prop_glow", transform.position, 0.5f);
            _near = near;
            float dt = Time.deltaTime;
            _k = Mathf.MoveTowards(_k, near ? 1f : 0f, dt * (near ? 2.6f : 0.7f));
            _flash = Mathf.MoveTowards(_flash, 0f, dt * 2.2f);
            float t = Time.time * 2.1f + _phase, breathe = 1f + 0.09f * Mathf.Sin(t) + 0.05f * Mathf.Sin(t * 2.63f), m = (Mathf.Lerp(idle, awake, Mathf.SmoothStep(0f, 1f, _k)) + _flash * 1.4f) * breathe;
            for (int i = 0; i < glows.Length; i++)
            {
                Color c = _c[i];
                c.a = Mathf.Clamp01(_c[i].a * m);
                glows[i].color = c;
                glows[i].transform.localScale = _s[i] * (0.85f + 0.22f * _k + 0.25f * _flash);
            }
            if (body != null && (_k > 0f || _flash > 0f))
            {
                _mpb.SetColor(FlashId, new Color(color.r, color.g, color.b, 0.1f * _k + 0.45f * _flash));
                body.SetPropertyBlock(_mpb);
            }
            if (_k > 0.5f && Time.time > _nextMote && PropFx.Current != null)
            {
                _nextMote = Time.time + Random.Range(0.12f, 0.35f);
                PropFx.Current.Spark(StrikeBounds.center, color, 1, 1.4f, size.x * 0.4f);
            }
        }
    }
}
