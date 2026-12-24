using SON.Combat;
using SON.VFX;
using UnityEngine;

namespace SON.Enemies
{
    /// <summary>
    /// P2-13 vỏ chắn của quái Tinh Anh (spec §5.5: "cơ chế bảo vệ", chỉ lộ điểm yếu sau khi bị Địa Chấn hất vỡ vỏ).
    /// Vỏ chặn đòn đánh từ phía trước khi quái đang đi / đuổi / về / khựng. Ba cách vượt qua:
    /// đánh sau lưng, đánh lúc nó báo trước / ra đòn / hồi (vỏ hạ xuống), hoặc làm Choáng (Địa Chấn Hổ Phách,
    /// Thổ tuyệt kỹ, hay phá giáp) để vỡ vỏ trong <see cref="EnemyDefinitionSO.shellBreakTime"/> giây.
    /// Sóng đất (Địa Chấn, Trụ Hổ Phách) đi dưới vỏ nên không bị chặn.
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    public class EnemyShell : MonoBehaviour, IHitGuard
    {
        [Tooltip("Tấm vỏ trước mặt (hình giữ chỗ).")]
        [SerializeField] Transform shell;
        [Tooltip("Vỏ hạ xuống lúc quái ra đòn: dời tấm vỏ một đoạn này (local).")]
        [SerializeField] Vector3 loweredOffset = new Vector3(-0.5f, -0.9f, 0f);

        EnemyController _c;
        CombatTarget _t;
        Vector3 _shellBase;
        bool _wasStunned;

        public float BrokenRemaining { get; private set; }
        public bool Intact => BrokenRemaining <= 0f;
        public bool Enabled => _c != null && _c.Definition != null && _c.Definition.frontShell;

        /// <summary>Đang giơ vỏ chặn đòn phía trước.</summary>
        public bool Guarding
        {
            get
            {
                if (!Enabled || !Intact || !_t.IsAlive || _t.IsStunned) return false;
                EnemyState s = _c.State;
                return s == EnemyState.Patrol || s == EnemyState.Chase || s == EnemyState.Return || s == EnemyState.Flinch
                       || s == EnemyState.Shift || s == EnemyState.Hold || s == EnemyState.Alerted || s == EnemyState.Search;
            }
        }

        public void Configure(Transform shellVisual) => shell = shellVisual;

        void Awake()
        {
            _c = GetComponent<EnemyController>();
            _t = GetComponent<CombatTarget>();
            if (shell != null) _shellBase = shell.localPosition;
            _t.SetGuard(this);
            _c.WasReset += OnReset;
        }

        void OnDestroy()
        {
            if (_c != null) _c.WasReset -= OnReset;
        }

        void OnReset(EnemyController c)
        {
            BrokenRemaining = 0f;
            _wasStunned = false;
        }

        public bool TryBlock(int attackerSide)
        {
            if (!Guarding || attackerSide != _c.Facing) return false;
            EnemyDefinitionSO d = _c.Definition;
            Vector2 c = _t.Center;
            if (d.blockVfx != null) VfxPool.Play(d.blockVfx, new Vector3(c.x, transform.position.y, 0f), _c.Facing < 0);
            return true;
        }

        void Update()
        {
            if (!Enabled) return;
            bool stunned = _t.IsStunned;
            if (stunned && !_wasStunned && Intact) Break();
            _wasStunned = stunned;
            if (BrokenRemaining > 0f) BrokenRemaining = Mathf.Max(0f, BrokenRemaining - Time.deltaTime);

            if (shell == null) return;
            bool show = Intact && _t.IsAlive;
            if (shell.gameObject.activeSelf != show) shell.gameObject.SetActive(show);
            Vector3 target = Guarding ? _shellBase : _shellBase + loweredOffset;
            shell.localPosition = Vector3.Lerp(shell.localPosition, target, 1f - Mathf.Exp(-18f * Time.deltaTime));
        }

        void Break()
        {
            EnemyDefinitionSO d = _c.Definition;
            BrokenRemaining = d.shellBreakTime;
            Vector2 c = _t.Center;
            if (d.shellBreakVfx != null) VfxPool.Play(d.shellBreakVfx, new Vector3(c.x, c.y, 0f));
            CombatFeed.Push(new FeedEntry { Position = c + Vector2.up * 0.8f, Kind = FeedKind.Notice, Label = "VỠ VỎ!", Element = d.element, Time = Time.time });
        }
    }
}
