using SON.Combat;
using SON.Core;
using SON.VFX;
using UnityEngine;

namespace SON.Enemies
{
    /// <summary>
    /// P2-14 bẫy gai sàn trong phòng Boss (phase 2–3). Báo trước bằng dải sàn nháy đỏ, rồi gai trồi lên:
    /// SON đứng trong vùng thì mất máu, phải lên bục / bám tường để né (kết hợp Traversal, spec §5.5).
    /// Gốc ở giữa mép trên dải sàn.
    /// </summary>
    public class BossArenaHazard : MonoBehaviour
    {
        public enum Phase { Idle, Warn, Active }

        [SerializeField] Vector2 size = new Vector2(12f, 3.5f);
        [Tooltip("Dải sàn nháy đỏ (hình giữ chỗ).")]
        [SerializeField] Renderer warnStrip;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color WarnA = new Color(0.55f, 0.08f, 0.06f);
        static readonly Color WarnB = new Color(1f, 0.25f, 0.15f);

        MaterialPropertyBlock _block;
        float _timer, _warn, _active, _damage;
        VfxClipSO _vfx;
        ElementType _element;
        bool _landed;

        public Phase State { get; private set; }
        public Rect Area
        {
            get
            {
                Vector3 p = transform.position;
                return new Rect(p.x - size.x * 0.5f, p.y, size.x, size.y);
            }
        }

        public void Configure(Vector2 areaSize, Renderer strip)
        {
            size = areaSize;
            warnStrip = strip;
        }

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            if (warnStrip != null) warnStrip.enabled = false;
        }

        public void Trigger(float warn, float active, float damage, ElementType element, VfxClipSO vfx)
        {
            _warn = warn;
            _active = active;
            _damage = damage;
            _element = element;
            _vfx = vfx;
            _timer = 0f;
            _landed = false;
            State = Phase.Warn;
            if (warnStrip != null) warnStrip.enabled = true;
        }

        public void Stop()
        {
            State = Phase.Idle;
            if (warnStrip != null) warnStrip.enabled = false;
        }

        void Update()
        {
            if (State == Phase.Idle) return;
            _timer += Time.deltaTime;
            if (State == Phase.Warn)
            {
                if (warnStrip != null)
                {
                    float k = 0.5f + 0.5f * Mathf.Sin(_timer * (10f + 20f * _timer / Mathf.Max(0.01f, _warn)));
                    _block.SetColor(BaseColorId, Color.Lerp(WarnA, WarnB, k));
                    warnStrip.SetPropertyBlock(_block);
                }
                if (_timer >= _warn)
                {
                    State = Phase.Active;
                    _timer = 0f;
                    if (warnStrip != null) warnStrip.enabled = false;
                    if (_vfx != null) VfxPool.Play(_vfx, transform.position);
                }
                return;
            }

            PlayerHealth p = PlayerHealth.Current;
            if (!_landed && p != null && !p.IsDead && Area.Overlaps(p.Hurtbox))
                _landed = p.TakeHit(_damage, _element, new Vector2(p.Center.x, transform.position.y - 1f), 0.6f);
            if (_timer >= _active) Stop();
        }

        void OnDrawGizmos()
        {
            Rect a = Area;
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.5f);
            Gizmos.DrawWireCube(new Vector3(a.center.x, a.center.y, 0f), new Vector3(a.width, a.height, 0.2f));
        }
    }
}
