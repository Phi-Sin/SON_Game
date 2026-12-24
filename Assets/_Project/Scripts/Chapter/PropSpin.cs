using SON.Combat;
using SON.Core;
using SON.World;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Bánh răng, van xả: quay đều; đánh trúng thì quay tít rồi chậm dần, van còn phụt hơi.</summary>
    public class PropSpin : MonoBehaviour, IStrikeReceiver
    {
        [SerializeField] float radius = 2f;
        [SerializeField] float idle = 14f;
        [SerializeField] bool valve;
        [SerializeField] Color spark = new Color(1f, 0.75f, 0.4f);
        Renderer _r;
        float _boost, _next;

        public bool StopsShots => false;
        public Rect StrikeBounds => new Rect((Vector2)transform.position - Vector2.one * radius, Vector2.one * (radius * 2f));
        public void Configure(float r, float degreesPerSecond, bool isValve, Color c) { radius = r; idle = degreesPerSecond; valve = isValve; spark = c; }

        void Awake() => _r = GetComponent<Renderer>();
        void OnEnable() => StrikeReceivers.Add(this);
        void OnDisable() => StrikeReceivers.Remove(this);

        public void Struck(ElementType e, Rect area)
        {
            _boost = (area.center.x < transform.position.x ? -1f : 1f) * 620f;
            AudioDirector.PlayAt("prop_gear", transform.position);
            if (PropFx.Current != null) PropFx.Current.Spark(transform.position, spark, 14, 7f, radius * 0.6f);
        }

        void Update()
        {
            if (!_r.isVisible) return;
            _boost = Mathf.MoveTowards(_boost, 0f, Time.deltaTime * 240f);
            transform.Rotate(0f, 0f, (idle + _boost) * Time.deltaTime);
            if (!valve || Mathf.Abs(_boost) < 60f || Time.time < _next) return;
            _next = Time.time + 0.05f;
            if (PropFx.Current != null) PropFx.Current.Spark((Vector2)transform.position + Vector2.up * radius, new Color(0.9f, 0.95f, 1f, 0.6f), 2, 6f, 0.3f);
        }
    }
}
