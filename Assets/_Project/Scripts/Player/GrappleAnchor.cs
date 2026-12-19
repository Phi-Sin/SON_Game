using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Player
{
    /// <summary>Tìm nụ hoa neo cho Vine Grapple (bản thật: <see cref="GrappleAnchor"/>; test dùng bản giả).</summary>
    public interface IGrappleAnchorQuery
    {
        /// <summary>Nụ hoa gần nhất trong tầm, ưu tiên nụ ở trên SON và không bị địa hình che.</summary>
        bool TryFindBest(Vector2 center, float radius, int worldMask, out IGrappleAnchor anchor);
    }

    public interface IGrappleAnchor
    {
        Vector2 Position { get; }
        void SetHighlighted(bool on);
        void OnLatched();
    }

    /// <summary>
    /// Nụ hoa neo trên trần hoặc vách đá vôi (spec §4.2, Vine Grapple). SON ở trong tầm thì nụ sáng lên;
    /// giữ nút Bash / Móc để bắn dây leo bám vào rồi đu con lắc. Hình giữ chỗ: khối cầu hồng.
    /// </summary>
    [NoAutoStaticsCleanup] // danh sách tự dọn qua OnEnable/OnDisable
    public class GrappleAnchor : MonoBehaviour, IGrappleAnchor
    {
        static readonly List<GrappleAnchor> s_active = new List<GrappleAnchor>(32);
        public static readonly IGrappleAnchorQuery Query = new Registry();
        public static IReadOnlyList<GrappleAnchor> Active => s_active;

        [Tooltip("Màu khi SON trong tầm móc.")]
        [SerializeField] Color highlightColor = new Color(1f, 0.95f, 0.55f);
        [SerializeField, Min(1f)] float highlightScale = 1.35f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        Renderer _renderer;
        MaterialPropertyBlock _block;
        Vector3 _baseScale;
        bool _highlighted;
        float _latchPulse;

        public Vector2 Position => transform.position;
        public bool Highlighted => _highlighted;

        void Awake()
        {
            _renderer = GetComponentInChildren<Renderer>();
            _block = new MaterialPropertyBlock();
            _baseScale = transform.localScale;
        }

        void OnEnable() => s_active.Add(this);
        void OnDisable()
        {
            s_active.Remove(this);
            SetHighlighted(false);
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

        public void OnLatched() => _latchPulse = 0.25f;

        void Update()
        {
            _latchPulse -= Time.deltaTime;
            float s = _highlighted ? highlightScale + Mathf.Sin(Time.unscaledTime * 9f) * 0.06f : 1f;
            if (_latchPulse > 0f) s += _latchPulse * 1.6f;
            transform.localScale = _baseScale * s;
        }

        sealed class Registry : IGrappleAnchorQuery
        {
            public bool TryFindBest(Vector2 center, float radius, int worldMask, out IGrappleAnchor anchor)
            {
                anchor = null;
                float best = float.MaxValue;
                float r2 = radius * radius;
                for (int i = 0; i < s_active.Count; i++)
                {
                    GrappleAnchor a = s_active[i];
                    Vector2 d = a.Position - center;
                    float d2 = d.sqrMagnitude;
                    if (d2 > r2) continue;
                    // nụ ở dưới SON khó đu: tính như xa gấp đôi
                    float score = d.y < -0.5f ? d2 * 4f : d2;
                    if (score >= best) continue;
                    if (worldMask != 0 && d2 > 0.01f &&
                        Physics.Raycast(center, d / Mathf.Sqrt(d2), Mathf.Sqrt(d2) - 0.4f, worldMask, QueryTriggerInteraction.Ignore))
                        continue; // bị địa hình che
                    best = score;
                    anchor = a;
                }
                return anchor != null;
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.95f, 0.55f, 0.75f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, 0.6f);
        }
    }
}
