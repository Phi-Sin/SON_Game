using SON.Player;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Một vạt nước cắt ngang: mặt nước là dây lò xo một chiều nên gợn sóng khi SON lội, nhảy xuống, hay thác đổ vào.
    /// Chỉ là hình ảnh; chỗ nguy hiểm vẫn do <see cref="HazardZone"/> lo.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class WaterSheet : MonoBehaviour
    {
        [SerializeField] float width = 8f, depth = 2f;
        [Tooltip("Chỗ thác đổ vào (u, tính từ mép trái), âm = không có.")]
        [SerializeField] float fallAt = -1f;
        [Tooltip("Độ sệt: nước trong 1, dịch đặc 3.")]
        [SerializeField] float thickness = 1f;
        [SerializeField] ParticleSystem splash;

        const float Step = 0.25f;
        float[] _h, _v;
        Vector3[] _pos; Vector2[] _uv, _k;
        Mesh _mesh;
        float _clock, _lastX;
        bool _in;
        Camera _cam;
        OriMovementController _player;

        public void Configure(float w, float d, float fall, float thick, ParticleSystem drops) { width = w; depth = d; fallAt = fall; thickness = thick; splash = drops; }

        void OnEnable()
        {
            int n = Mathf.Max(3, Mathf.CeilToInt(width / Step) + 1);
            _h = new float[n]; _v = new float[n];
            _pos = new Vector3[n * 2]; _uv = new Vector2[n * 2]; _k = new Vector2[n * 2];
            var tri = new int[(n - 1) * 6];
            for (int i = 0; i < n - 1; i++) { int a = i * 2, b = i * 6; tri[b] = a; tri[b + 1] = a + 2; tri[b + 2] = a + 1; tri[b + 3] = a + 1; tri[b + 4] = a + 2; tri[b + 5] = a + 3; }
            _mesh = new Mesh { name = "Water", hideFlags = HideFlags.HideAndDontSave };
            _mesh.MarkDynamic();
            Shape();
            _mesh.triangles = tri;
            _mesh.bounds = new Bounds(new Vector3(width * 0.5f, -depth * 0.5f, 0f), new Vector3(width, depth + 4f, 1f));
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        void OnDisable() { if (_mesh != null) Destroy(_mesh); }

        void Shape()
        {
            int n = _h.Length;
            float x0 = transform.position.x, t = Time.time, dx = width / (n - 1);
            AreaStage s = AreaStage.Current;
            float lift = s != null ? s.Warp(new Vector2(x0 + width * 0.5f, transform.position.y)).y - transform.position.y : 0f;
            for (int i = 0; i < n; i++)
            {
                float x = i * dx, wx = x0 + x;
                float y = lift + _h[i] + (Mathf.Sin(wx * 0.9f + t * 1.5f) * 0.045f + Mathf.Sin(wx * 2.1f - t * 2.2f) * 0.025f) / thickness;
                float slope = i > 0 && i < n - 1 ? (_h[i + 1] - _h[i - 1]) / (2f * dx) : 0f;
                _pos[i * 2] = new Vector3(x, y, 0f); _pos[i * 2 + 1] = new Vector3(x, -depth, 0f);
                _uv[i * 2] = new Vector2(x, 0f); _uv[i * 2 + 1] = new Vector2(x, depth + y);
                _k[i * 2] = _k[i * 2 + 1] = new Vector2(depth, slope);
            }
            _mesh.SetVertices(_pos); _mesh.SetUVs(0, _uv); _mesh.SetUVs(1, _k);
        }

        /// <summary>Đẩy mặt nước tại x (u thế giới); lực âm = ấn xuống.</summary>
        public void Poke(float worldX, float force, float radius = 0.9f)
        {
            float dx = width / (_h.Length - 1), x = worldX - transform.position.x;
            int a = Mathf.Max(0, Mathf.FloorToInt((x - radius) / dx)), b = Mathf.Min(_h.Length - 1, Mathf.CeilToInt((x + radius) / dx));
            for (int i = a; i <= b; i++) { float k = 1f - Mathf.Abs(i * dx - x) / radius; if (k > 0f) _v[i] += force * k; }
        }

        void Update()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            Vector3 c = _cam.transform.position, p = transform.position;
            if (c.x + 48f < p.x || c.x - 48f > p.x + width || Mathf.Abs(c.y - p.y) > 40f + depth) return;
            Touch();
            _clock = Mathf.Min(_clock + Time.deltaTime, 0.05f);
            const float dt = 1f / 120f;
            while (_clock >= dt) { _clock -= dt; Simulate(dt); }
            Shape();
        }

        void Touch()
        {
            if (_player == null) { _player = FindAnyObjectByType<OriMovementController>(); if (_player == null) return; }
            if (_player.Motor == null) return;
            Vector2 at = _player.transform.position, v = _player.Motor.Velocity;
            Vector3 p = transform.position;
            bool inside = at.x > p.x && at.x < p.x + width && at.y < p.y + 0.15f && at.y > p.y - depth - 0.6f;
            if (inside && !_in) { float k = Mathf.Clamp(Mathf.Abs(v.y) * 0.16f + Mathf.Abs(v.x) * 0.04f, 0.6f, 6f); Poke(at.x, -k, 1.3f); Drops(at.x, (int)(5 + k * 5f), 2.5f + k); }
            else if (inside)
            {
                float move = Mathf.Abs(at.x - _lastX);
                if (move > 0.001f) Poke(at.x + Mathf.Sign(v.x) * 0.5f, Mathf.Min(0.55f, move * 1.4f), 0.7f);
                if (Mathf.Abs(v.x) > 5f && Random.value < Time.deltaTime * 26f) Drops(at.x, 2, 2.4f);
            }
            else if (_in && v.y > 4f) { Poke(at.x, 2.4f, 1.1f); Drops(at.x, 8, 4f); }
            _in = inside; _lastX = at.x;
        }

        void Drops(float x, int n, float power)
        {
            if (splash == null) return;
            AreaStage s = AreaStage.Current;
            float y = s != null ? s.Warp(new Vector2(x, transform.position.y)).y : transform.position.y;
            for (int i = 0; i < n; i++)
                splash.Emit(new ParticleSystem.EmitParams { position = new Vector3(x + Random.Range(-0.6f, 0.6f), y, -0.5f), velocity = new Vector3(Random.Range(-power, power) * 0.8f, Random.Range(1f, power * 1.5f), 0f), startSize = Random.Range(0.1f, 0.24f) }, 1);
        }

        void Simulate(float dt)
        {
            int n = _h.Length;
            if (fallAt >= 0f && Random.value < 0.25f) Poke(transform.position.x + fallAt + Random.Range(-1f, 1f), Random.Range(-0.3f, 0.2f), 0.6f);
            float tension = 260f, spring = 9f, damp = 1.6f * thickness;
            for (int i = 0; i < n; i++)
            {
                float l = i > 0 ? _h[i - 1] : _h[i], r = i < n - 1 ? _h[i + 1] : _h[i];
                _v[i] += ((l + r - 2f * _h[i]) * tension - _h[i] * spring - _v[i] * damp) * dt;
            }
            float cap = Mathf.Min(0.9f, depth * 0.7f);
            for (int i = 0; i < n; i++) _h[i] = Mathf.Clamp(_h[i] + _v[i] * dt, -cap, cap);
        }
    }
}
