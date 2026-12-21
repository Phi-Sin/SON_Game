using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Player
{
    /// <summary>
    /// Mục tiêu Tidal Bash đặt trong màn: giọt sương lơ lửng. Mục tiêu khác (quái đang choáng) đăng ký qua
    /// <see cref="Register"/> để Tidal Bash tìm chung.
    /// Bị Bash thì giật ngược theo hướng ngược lại rồi trôi về chỗ cũ.
    /// </summary>
    [NoAutoStaticsCleanup] // danh sách tự dọn qua OnEnable/OnDisable
    public class BashTarget : MonoBehaviour, IBashTarget
    {
        static readonly List<BashTarget> s_active = new List<BashTarget>(32);
        static readonly List<IBashTarget> s_external = new List<IBashTarget>(32);

        /// <summary>Thêm một mục tiêu Bash không phải giọt sương (quái đang choáng). Gọi trong OnEnable.</summary>
        public static void Register(IBashTarget target) { if (!s_external.Contains(target)) s_external.Add(target); }
        /// <summary>Gỡ mục tiêu đã thêm. Gọi trong OnDisable.</summary>
        public static void Unregister(IBashTarget target) => s_external.Remove(target);

        [Tooltip("Sau khi bị Bash, chờ bao lâu mới Bash lại được.")]
        [SerializeField, Min(0f)] float rebashDelay = 0.35f;
        [Tooltip("Khoảng giật ngược khi bị Bash.")]
        [SerializeField, Min(0f)] float recoilDistance = 1.2f;
        [Tooltip("Thời gian trôi về chỗ cũ.")]
        [SerializeField, Min(0.01f)] float returnTime = 0.5f;
        [Tooltip("Biên độ nhấp nhô lơ lửng.")]
        [SerializeField, Min(0f)] float bobAmplitude = 0.15f;
        [Tooltip("Phóng to khi SON trong tầm Bash.")]
        [SerializeField, Min(1f)] float highlightScale = 1.45f;
        [Tooltip("Màu khi SON trong tầm Bash.")]
        [SerializeField] Color highlightColor = new Color(1f, 0.95f, 0.55f);

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        Renderer _renderer;
        MaterialPropertyBlock _block;
        Vector3 _baseScale;
        bool _highlighted;

        Vector3 _home;
        Vector3 _recoil;
        float _cooldown;
        float _phase;

        public static IReadOnlyList<BashTarget> Active => s_active;
        public static readonly IBashTargetQuery Query = new Registry();

        public Vector2 Position => transform.position;
        /// <summary>Vừa bị Bash (Boss: lõi lộ ra ở cửa sổ phản công).</summary>
        public event Action<BashTarget, Vector2> Bashed;
        public bool CanBeBashed => _cooldown <= 0f && isActiveAndEnabled;

        void Awake()
        {
            _home = transform.position;
            _baseScale = transform.localScale;
            _renderer = GetComponent<Renderer>();
            _block = new MaterialPropertyBlock();
            _phase = _home.x * 0.37f;
        }

        void OnEnable() => s_active.Add(this);
        void OnDisable() => s_active.Remove(this);

        /// <summary>Đặt giọt sương tới chỗ mới (giọt sinh ra từ phản ứng Ngưng Sương Hồi Năng).</summary>
        public void Place(Vector3 position)
        {
            _home = position;
            _recoil = Vector3.zero;
            _cooldown = 0f;
            transform.position = position;
        }

        public void SetHighlighted(bool on)
        {
            if (_highlighted == on) return;
            _highlighted = on;
            if (_renderer == null) return;
            _block.Clear();
            if (on) _block.SetColor(BaseColorId, highlightColor);
            _renderer.SetPropertyBlock(_block);
        }

        public void OnBashed(Vector2 launchDirection)
        {
            _cooldown = rebashDelay;
            _recoil = -(Vector3)(launchDirection.normalized * recoilDistance);
            Bashed?.Invoke(this, launchDirection);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _cooldown -= dt;
            _recoil = Vector3.MoveTowards(_recoil, Vector3.zero, recoilDistance / returnTime * dt);
            float bob = Mathf.Sin(Time.time * 2.2f + _phase) * bobAmplitude;
            transform.position = _home + _recoil + Vector3.up * bob;
            float pulse = _highlighted ? highlightScale + Mathf.Sin(Time.unscaledTime * 10f) * 0.08f : 1f;
            transform.localScale = _baseScale * pulse;
        }

        sealed class Registry : IBashTargetQuery
        {
            public bool TryFindNearest(Vector2 center, float radius, out IBashTarget target)
            {
                target = null;
                float best = radius * radius;
                for (int i = 0; i < s_active.Count; i++)
                {
                    BashTarget t = s_active[i];
                    if (!t.CanBeBashed) continue;
                    float d = (t.Position - center).sqrMagnitude;
                    if (d <= best)
                    {
                        best = d;
                        target = t;
                    }
                }
                for (int i = 0; i < s_external.Count; i++)
                {
                    IBashTarget t = s_external[i];
                    if (!t.CanBeBashed) continue;
                    float d = (t.Position - center).sqrMagnitude;
                    if (d <= best)
                    {
                        best = d;
                        target = t;
                    }
                }
                return target != null;
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 0.9f, 1f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, 0.5f);
        }
    }
}
