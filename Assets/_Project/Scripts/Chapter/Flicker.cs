using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Quầng sáng đèn thở nhẹ (nhuộm và co giãn theo sin lệch pha).</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class Flicker : MonoBehaviour
    {
        [SerializeField] float amount = 0.12f;
        [SerializeField] float speed = 3f;
        SpriteRenderer _r;
        Color _c;
        Vector3 _s;
        float _p;

        public void Configure(float a, float s) { amount = a; speed = s; }

        void Awake()
        {
            _r = GetComponent<SpriteRenderer>();
            _c = _r.color;
            _s = transform.localScale;
            _p = transform.position.x * 1.7f + transform.position.y;
        }

        void Update()
        {
            if (!_r.isVisible) return;
            float t = Time.time * speed + _p;
            float k = 1f + amount * (Mathf.Sin(t) * 0.6f + Mathf.Sin(t * 2.7f) * 0.4f);
            Color c = _c;
            c.a = _c.a * k;
            _r.color = c;
            transform.localScale = _s * (1f + (k - 1f) * 0.35f);
        }
    }
}
