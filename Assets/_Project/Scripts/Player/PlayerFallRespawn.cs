using UnityEngine;

namespace SON.Player
{
    /// <summary>
    /// Rơi xuống vực (dưới <see cref="killY"/>) thì đưa SON về chỗ đứng vững gần nhất.
    /// P2-12: nếu SON có <see cref="SON.Combat.PlayerHealth"/> thì rơi vực còn mất một phần máu.
    /// </summary>
    [RequireComponent(typeof(OriMovementController))]
    public class PlayerFallRespawn : MonoBehaviour
    {
        [Tooltip("Độ cao (y) coi như đã rơi xuống vực.")]
        [SerializeField] float killY = -40f;
        [Tooltip("Phải đứng trên nền liên tục bao lâu mới ghi nhớ làm điểm hồi sinh.")]
        [SerializeField] float safeGroundTime = 0.25f;
        [Tooltip("Hai bên chân phải còn nền rộng chừng này (u) mới ghi nhớ, để hồi sinh xong không trượt ngay xuống lại.")]
        [SerializeField] float edgeMargin = 1f;

        OriMovementController _controller;
        SON.Combat.PlayerHealth _health;
        Vector2 _safePosition;
        float _groundedTime;

        public Vector2 SafePosition => _safePosition;
        /// <summary>Đặt chỗ đứng vững (vừa sang khu mới).</summary>
        public void SetSafe(Vector2 p) { _safePosition = p; _groundedTime = 0f; }

        void Awake()
        {
            _controller = GetComponent<OriMovementController>();
            _health = GetComponent<SON.Combat.PlayerHealth>();
            _safePosition = transform.position;
        }

        bool Firm(Vector3 p) => Floor(p.x - edgeMargin, p.y) && Floor(p.x + edgeMargin, p.y);
        static bool Floor(float x, float y) =>
            Physics.Raycast(new Vector3(x, y + 0.6f, 0f), Vector3.down, 1.6f, WorldLayers.WorldMask | 1 << WorldLayers.OneWay, QueryTriggerInteraction.Ignore);

        void FixedUpdate()
        {
            var motor = _controller.Motor;
            if (motor == null) return;

            if (motor.Grounded && !UnstableGround.Contains(_controller.Body.Ground))
            {
                _groundedTime += Time.fixedDeltaTime;
                if (_groundedTime >= safeGroundTime && Firm(transform.position)) _safePosition = transform.position;
            }
            else
            {
                _groundedTime = 0f;
            }

            if (transform.position.y >= killY) return;
            // P2-12: có máu thì rơi vực mất máu (PlayerHealth lo), không thì chỉ đưa về chỗ đứng vững
            if (_health != null) _health.FallOut(_safePosition);
            else _controller.Teleport(_safePosition);
        }
    }
}
