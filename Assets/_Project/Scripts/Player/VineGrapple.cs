using UnityEngine;

namespace SON.Player
{
    /// <summary>
    /// Vine Grapple — Móc Dây Leo (P3-02, Hệ Mộc, spec §4.2): ở gần nụ hoa neo, nhấn và giữ nút Bash / Móc
    /// (L, chuột phải, LT) để bắn dây leo bám vào, đu con lắc (trái / phải đẩy đà, lên / xuống thu / thả dây),
    /// thả nút để văng đi giữ đà, hoặc nhảy để bật lên. Tidal Bash được ưu tiên khi có mục tiêu Bash trong tầm.
    /// Không cấp phát bộ nhớ mỗi bước.
    /// </summary>
    public class VineGrapple
    {
        readonly MovementTuningSO _tuning;
        readonly IGrappleAnchorQuery _query;
        readonly int _worldMask;
        float _pressBuffer;

        public VineGrapple(MovementTuningSO tuning, IGrappleAnchorQuery query, int worldMask)
        {
            _tuning = tuning;
            _query = query;
            _worldMask = worldMask;
        }

        public bool Enabled { get; set; } = true;
        /// <summary>Nụ hoa đang móc vào (null nếu không đu).</summary>
        public IGrappleAnchor Anchor { get; private set; }
        /// <summary>Nụ hoa gần nhất trong tầm (chưa móc).</summary>
        public IGrappleAnchor Candidate { get; private set; }
        public bool LatchedThisStep { get; private set; }
        public bool IsAttached => Anchor != null;

        /// <summary>Gọi mỗi bước FixedUpdate sau <see cref="TidalBash.Tick"/>, trước <see cref="PlayerMotor.Step"/>.</summary>
        public void Tick(in MotorInput input, PlayerMotor motor, Vector2 center, float dt, bool bashHasPriority)
        {
            LatchedThisStep = false;

            if (Anchor != null)
            {
                // motor tự buông khi nhảy, bị đánh, dịch chuyển
                if (!motor.IsGrappling) { Anchor = null; return; }
                if (!Enabled || !input.BashHeld)
                {
                    motor.ReleaseGrapple(_tuning.grappleReleaseBoost);
                    Anchor = null;
                }
                return;
            }

            if (input.BashPressed) _pressBuffer = _tuning.jumpBufferTime;
            else _pressBuffer -= dt;

            IGrappleAnchor best = null;
            if (Enabled && !bashHasPriority && !motor.IsBashAiming && _query != null)
                _query.TryFindBest(center, _tuning.grappleRadius, _worldMask, out best);
            SetCandidate(best);

            if (best == null || _pressBuffer <= 0f || !input.BashHeld) return;
            _pressBuffer = 0f;
            float dist = Vector2.Distance(center, best.Position);
            motor.BeginGrapple(best.Position, dist * _tuning.grappleSnap);
            Anchor = best;
            best.OnLatched();
            SetCandidate(null);
            LatchedThisStep = true;
        }

        void SetCandidate(IGrappleAnchor a)
        {
            if (ReferenceEquals(a, Candidate)) return;
            Candidate?.SetHighlighted(false);
            Candidate = a;
            Candidate?.SetHighlighted(true);
        }

        /// <summary>Buông dây ngay (dịch chuyển, tắt kỹ năng).</summary>
        public void Cancel(PlayerMotor motor)
        {
            SetCandidate(null);
            if (Anchor == null) return;
            motor?.ReleaseGrapple(1f);
            Anchor = null;
        }
    }
}
