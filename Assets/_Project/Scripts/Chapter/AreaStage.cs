using SON.Player;
using SON.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SON.Chapter
{
    /// <summary>
    /// Sân khấu của một khu: đẩy bản đồ địa hình, bản đồ sáng, gió và vết SON đi qua cho mọi shader của khu,
    /// chuyển không khí mượt khi vùng đất hồi sinh, đặt góc máy, và tung lá theo gió lúc SON lướt hoặc đáp đất.
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(590)] // sau CinemachineBrain, trước các tấm bám camera
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class AreaStage : MonoBehaviour
    {
        [SerializeField] Texture2D field, lightMap, noise;
        [SerializeField] Vector2 size = Vector2.one;
        [Tooltip("Độ lượn của mặt đất (chỉ là hình, va chạm giữ nguyên).")]
        [SerializeField] float warp = 1f;
        [SerializeField] AreaMoodSO barren, restored;
        [SerializeField] ParticleSystem leaves;
        [SerializeField] Volume volume;
        [Header("Góc máy: ống kính rộng hơn, đứng gần hơn để lớp gần xa trượt rõ")]
        [SerializeField] float fieldOfView = 40f;
        [SerializeField] float cameraDistance = 46.4f;

        const int Trail = 16, Bursts = 4;
        static readonly int FieldId = Shader.PropertyToID("_SonField"), LightId = Shader.PropertyToID("_SonLight"), NoiseId = Shader.PropertyToID("_SonNoise"),
            AreaId = Shader.PropertyToID("_SonArea"), WindId = Shader.PropertyToID("_SonWind"), PlayerId = Shader.PropertyToID("_SonPlayer"), TrailId = Shader.PropertyToID("_SonTrail"),
            BurstId = Shader.PropertyToID("_SonBurst"), AmbId = Shader.PropertyToID("_SonAmb"), SunId = Shader.PropertyToID("_SonSun"), FogId = Shader.PropertyToID("_SonFog"),
            RimId = Shader.PropertyToID("_SonRim"), SelfId = Shader.PropertyToID("_SonSelf"), SunDirId = Shader.PropertyToID("_SonSunDir");
        readonly Vector4[] _trail = new Vector4[Trail], _burst = new Vector4[Bursts];
        int _nextTrail, _nextBurst;
        Vector2 _lastMark;
        bool _wasDashing, _wasGrounded = true;
        float _lastVy, _blend, _target;
        OriMovementController _player;
        CameraDirector _director;

        public static AreaStage Current { get; private set; }
        /// <summary>0 = hoang tàn, 1 = đã hồi sinh (chạy mượt).</summary>
        public float Restoring => _blend;
        public AreaMoodSO Barren => barren;
        public AreaMoodSO Alive => restored != null ? restored : barren;

        public void Configure(Texture2D f, Texture2D l, Texture2D n, Vector2 s, AreaMoodSO a, AreaMoodSO b, ParticleSystem p, Volume v)
        {
            field = f; lightMap = l; noise = n; size = s; barren = a; restored = b; leaves = p; volume = v;
        }

        public void SetRestored(bool on, bool snap)
        {
            _target = on ? 1f : 0f;
            if (snap) _blend = _target;
        }

        void OnEnable()
        {
            Current = this;
            for (int i = 0; i < Trail; i++) _trail[i] = Vector4.zero;
            for (int i = 0; i < Bursts; i++) _burst[i] = Vector4.zero;
            Push();
            if (!Application.isPlaying) return;
            _director = FindAnyObjectByType<CameraDirector>();
            if (_director != null) _director.SetView(fieldOfView, cameraDistance);
        }

        void OnDisable()
        {
            if (Current != this) return;
            Current = null;
            Shader.SetGlobalVector(AreaId, new Vector4(1f, 1f, 0f, 0f));
            if (_director != null) _director.ResetView();
        }

        float WarpY(float x) => warp * (0.42f * Mathf.Sin(x * 0.131f + 1.3f) + 0.24f * Mathf.Sin(x * 0.287f + 4.1f) + 0.10f * Mathf.Sin(x * 0.61f));
        float WarpX(float y) => warp * (0.20f * Mathf.Sin(y * 0.21f + 0.7f) + 0.10f * Mathf.Sin(y * 0.53f + 2f));
        /// <summary>Chỗ một điểm trong game hiện ra trên hình (mặt đất lượn nhẹ, khớp SonCommon.hlsl).</summary>
        public Vector2 Warp(Vector2 p) { p.x += WarpX(p.y); p.y += WarpY(p.x); return p; }

        void LateUpdate()
        {
            _blend = Mathf.MoveTowards(_blend, _target, Time.unscaledDeltaTime / 5f);
            if (Application.isPlaying) Follow(Time.deltaTime);
            Push();
        }

        void Follow(float dt)
        {
            for (int i = 0; i < Trail; i++) _trail[i].w = Mathf.Max(0f, _trail[i].w - dt * 0.85f);
            for (int i = 0; i < Bursts; i++) { _burst[i].z += dt; if (_burst[i].z > 2.2f) _burst[i].w = 0f; }
            if (_player == null) { _player = FindAnyObjectByType<OriMovementController>(); if (_player == null) return; }
            PlayerMotor m = _player.Motor;
            if (m == null) return;
            Vector2 at = _player.Visual != null ? (Vector2)_player.Visual.position : (Vector2)_player.transform.position, v = m.Velocity;
            if ((at - _lastMark).sqrMagnitude > 0.5f)
            {
                _lastMark = at;
                Vector2 q = Warp(at + Vector2.up * 0.6f);
                _trail[_nextTrail] = new Vector4(q.x, q.y, v.x, 1f);
                _nextTrail = (_nextTrail + 1) % Trail;
                if (m.Grounded && Mathf.Abs(v.x) > 6f && Random.value < 0.22f) Toss(at, 1, v * 0.25f, 1.6f);
            }
            if (m.IsDashing && !_wasDashing) { Gust(at, 1f); Toss(at, 16, v * 0.32f, 4.5f); }
            else if (m.Grounded && !_wasGrounded && _lastVy < -15f) { float k = Mathf.Clamp01(-_lastVy / 42f); Gust(at, 0.35f + k * 0.75f); Toss(at, 4 + (int)(k * 14f), Vector2.up * 2f, 5f); }
            else if (!m.Grounded && _wasGrounded && v.y > 8f) { Gust(at, 0.45f); Toss(at, 4, Vector2.up * 2f, 2.6f); }
            _wasDashing = m.IsDashing; _wasGrounded = m.Grounded; _lastVy = v.y;
            Vector2 p = Warp(at);
            Shader.SetGlobalVector(PlayerId, new Vector4(p.x, p.y, v.x, v.y));
        }

        /// <summary>Một luồng gió bùng ra từ điểm này: cỏ rạp hai bên, sương dạt đi.</summary>
        public void Gust(Vector2 at, float power)
        {
            Vector2 q = Warp(at);
            _burst[_nextBurst] = new Vector4(q.x, q.y, 0f, power);
            _nextBurst = (_nextBurst + 1) % Bursts;
        }

        void Toss(Vector2 at, int n, Vector2 v, float spread)
        {
            if (leaves == null) return;
            AreaMoodSO a = Barren, b = Alive;
            Vector2 q = Warp(at);
            for (int i = 0; i < n; i++)
            {
                Color c = Color.Lerp(Color.Lerp(a.leafA, b.leafA, _blend), Color.Lerp(a.leafB, b.leafB, _blend), Random.value);
                leaves.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(q.x + Random.Range(-1.1f, 1.1f), q.y + Random.Range(0.1f, 0.8f), -0.6f),
                    velocity = new Vector3(v.x + Random.Range(-spread, spread), v.y + Random.Range(1f, spread + 1.5f), 0f),
                    startColor = c, startSize = Random.Range(0.28f, 0.62f), rotation = Random.Range(0f, 360f), angularVelocity = Random.Range(-260f, 260f), startLifetime = Random.Range(1.1f, 2.6f)
                }, 1);
            }
        }

        static Vector4 Lin(Color c, float a = 1f) { c = c.linear; return new Vector4(c.r, c.g, c.b, a); }

        void Push()
        {
            if (barren == null || field == null) return;
            AreaMoodSO a = Barren, b = Alive; float k = Mathf.SmoothStep(0f, 1f, _blend);
            Shader.SetGlobalTexture(FieldId, field);
            Shader.SetGlobalTexture(LightId, lightMap);
            Shader.SetGlobalTexture(NoiseId, noise);
            Shader.SetGlobalVector(AreaId, new Vector4(size.x, size.y, warp, 1f));
            Shader.SetGlobalVector(AmbId, Lin(Color.Lerp(a.ambient, b.ambient, k)));
            Shader.SetGlobalVector(SunId, Lin(Color.Lerp(a.sun, b.sun, k)));
            Shader.SetGlobalVector(FogId, Lin(Color.Lerp(a.fog, b.fog, k)));
            Shader.SetGlobalVector(RimId, Lin(Color.Lerp(a.rim, b.rim, k)));
            float r = Mathf.Lerp(a.selfRadius, b.selfRadius, k);
            Shader.SetGlobalVector(SelfId, Lin(Color.Lerp(a.self, b.self, k), r * r));
            Shader.SetGlobalVector(SunDirId, Vector3.Lerp(a.sunDirection, b.sunDirection, k).normalized);
            float time = Application.isPlaying ? Time.time : 0f;
            Shader.SetGlobalVector(WindId, new Vector4(Mathf.Lerp(a.wind, b.wind, k), time, Mathf.Lerp(a.windDirection, b.windDirection, k), Mathf.Lerp(a.gust, b.gust, k)));
            Shader.SetGlobalVectorArray(TrailId, _trail);
            Shader.SetGlobalVectorArray(BurstId, _burst);
            if (volume == null || !Application.isPlaying) return;
            VolumeProfile p = volume.profile;
            if (p.TryGet(out Bloom bl)) { bl.intensity.value = Mathf.Lerp(a.bloom, b.bloom, k); bl.threshold.value = Mathf.Lerp(a.bloomThreshold, b.bloomThreshold, k); }
            if (p.TryGet(out Vignette vg)) vg.intensity.value = Mathf.Lerp(a.vignette, b.vignette, k);
            if (p.TryGet(out ColorAdjustments ca))
            {
                ca.postExposure.value = Mathf.Lerp(a.exposure, b.exposure, k);
                ca.contrast.value = Mathf.Lerp(a.contrast, b.contrast, k);
                ca.saturation.value = Mathf.Lerp(a.saturation, b.saturation, k);
            }
        }
    }
}
