using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Mảnh vỡ và đốm sáng dùng chung cho vật thể dọc đường của một khu. Số lượng cố định, không cấp phát lúc chơi.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // tự gán và xóa qua OnEnable/OnDisable
    public class PropFx : MonoBehaviour
    {
        const int Max = 40;
        [SerializeField] Sprite[] shards = System.Array.Empty<Sprite>();
        [SerializeField] Material material;
        [SerializeField] ParticleSystem sparks;
        [SerializeField] int order;

        struct Shard { public Vector2 p, v; public float spin, life, floor; public bool on; }
        readonly Shard[] _s = new Shard[Max];
        SpriteRenderer[] _r;
        int _next, _live;

        public static PropFx Current { get; private set; }

        public void Configure(Sprite[] s, Material m, ParticleSystem p, int o) { shards = s; material = m; sparks = p; order = o; }

        void Awake()
        {
            _r = new SpriteRenderer[Max];
            for (int i = 0; i < Max; i++)
            {
                var g = new GameObject("Shard");
                g.transform.SetParent(transform, false);
                _r[i] = g.AddComponent<SpriteRenderer>();
                _r[i].sharedMaterial = material;
                _r[i].sortingOrder = order;
                _r[i].enabled = false;
            }
        }

        void OnEnable() => Current = this;
        void OnDisable() { if (Current == this) Current = null; }

        /// <summary>Tung mảnh vỡ. <paramref name="kind"/>: 0 gốm, 1 gỗ, 2 đá, 3 kim loại.</summary>
        public void Shatter(Vector2 at, Vector2 size, int kind, int n, Vector2 push)
        {
            if (shards.Length == 0) return;
            for (int i = 0; i < n; i++)
            {
                int k = _next;
                _next = (_next + 1) % Max;
                if (!_s[k].on) _live++;
                _s[k] = new Shard
                {
                    p = at + new Vector2(Random.Range(-0.5f, 0.5f) * size.x, Random.Range(0.1f, 1f) * size.y),
                    v = push + new Vector2(Random.Range(-7f, 7f), Random.Range(5f, 15f)), spin = Random.Range(-600f, 600f), life = Random.Range(1.1f, 1.9f), floor = at.y + 0.15f, on = true,
                };
                _r[k].sprite = shards[(kind % 4 + (Random.value < 0.5f ? 0 : 4)) % shards.Length];
                _r[k].transform.localScale = Vector3.one * Random.Range(0.8f, 1.7f);
                _r[k].enabled = true;
            }
        }

        public void Spark(Vector2 at, Color c, int n, float speed, float spread = 0.6f)
        {
            if (sparks == null) return;
            for (int i = 0; i < n; i++)
                sparks.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(at.x + Random.Range(-spread, spread), at.y + Random.Range(-spread, spread), -0.4f),
                    velocity = new Vector3(Random.Range(-speed, speed), Random.Range(-speed * 0.3f, speed), 0f),
                    startColor = c, startSize = Random.Range(0.14f, 0.42f), startLifetime = Random.Range(0.7f, 1.7f),
                }, 1);
        }

        void Update()
        {
            if (_live == 0) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < Max; i++)
            {
                if (!_s[i].on) continue;
                ref Shard s = ref _s[i];
                s.life -= dt;
                if (s.life <= 0f) { s.on = false; _r[i].enabled = false; _live--; continue; }
                s.v.y -= 44f * dt;
                s.p += s.v * dt;
                if (s.p.y < s.floor && s.v.y < 0f) { s.p.y = s.floor; s.v = new Vector2(s.v.x * 0.5f, -s.v.y * 0.35f); s.spin *= 0.4f; }
                Transform t = _r[i].transform;
                t.position = new Vector3(s.p.x, s.p.y, -0.2f);
                t.Rotate(0f, 0f, s.spin * dt);
                _r[i].color = new Color(1f, 1f, 1f, Mathf.Clamp01(s.life * 2.5f));
            }
        }
    }
}
