using SON.Combat;
using SON.Core;
using SON.Player;
using SON.World;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Vật treo (đèn lồng, cờ, lồng sắt, chuông): đung đưa nhẹ theo gió, SON lướt qua thì bị hất, đánh trúng thì văng mạnh.
    /// Chuông còn ngân, tung đốm sáng và đẩy một luồng gió ra xung quanh.
    /// </summary>
    public class PropSway : MonoBehaviour, IStrikeReceiver
    {
        [SerializeField] Vector2 size = new Vector2(2f, 5f);
        [SerializeField] bool bell;
        [SerializeField] Color spark = Color.white;
        [Tooltip("Lực kéo về và độ hãm của con lắc.")]
        [SerializeField] float pull = 16f, damp = 1.1f;
        [SerializeField] float windDegrees = 2.2f;
        float _a, _w, _phase, _nextRing, _busy;
        Renderer _r;

        public bool StopsShots => false;
        public Rect StrikeBounds => new Rect(transform.position.x - size.x * 0.5f, transform.position.y - size.y, size.x, size.y * 0.75f);
        public float Angle => _a;
        public void Configure(Vector2 s, bool isBell, Color c) { size = s; bell = isBell; spark = c; }

        void Awake() { _r = GetComponentInChildren<Renderer>(); _phase = transform.position.x * 0.37f; }
        void OnEnable() => StrikeReceivers.Add(this);
        void OnDisable() => StrikeReceivers.Remove(this);

        public void Struck(ElementType e, Rect area)
        {
            float dir = area.center.x < transform.position.x ? 1f : -1f;
            Push(dir * 210f);
            Vector2 at = (Vector2)transform.position + Vector2.down * (size.y * 0.82f);
            if (PropFx.Current != null) PropFx.Current.Spark(at, spark, bell ? 22 : 9, bell ? 7f : 4f);
            if (bell) Ring(at);
            else AudioDirector.PlayAt("prop_chain", at);
        }

        void Ring(Vector2 at)
        {
            if (Time.time < _nextRing) return;
            _nextRing = Time.time + 0.4f;
            AudioDirector.PlayAt("prop_bell", at);
            if (AreaStage.Current != null) AreaStage.Current.Gust(at, 1.2f);
        }

        void Push(float w) { _w = Mathf.Clamp(_w + w, -260f, 260f); _busy = 6f; }

        void Update()
        {
            PlayerHealth p = PlayerHealth.Current;
            if (p != null && StrikeBounds.Overlaps(p.Hurtbox))
            {
                float vx = p.Motor != null ? p.Motor.Velocity.x : 0f;
                if (Mathf.Abs(vx) > 3f && Mathf.Abs(_w) < 60f) { Push(Mathf.Clamp(vx * 5.5f, -130f, 130f)); AudioDirector.PlayAt("prop_chain", transform.position, 0.5f); }
            }
            if (!_r.isVisible && _busy <= 0f) return;
            float dt = Mathf.Min(Time.deltaTime, 0.034f);
            _busy -= dt;
            _w += (-_a * pull - _w * damp) * dt;
            _a = Mathf.Clamp(_a + _w * dt, -62f, 62f);
            float t = Time.time + _phase;
            transform.localRotation = Quaternion.Euler(0f, 0f, _a + windDegrees * (Mathf.Sin(t * 0.9f) * 0.7f + Mathf.Sin(t * 1.73f) * 0.3f));
        }
    }
}
