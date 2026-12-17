using UnityEngine;

namespace SON.Player
{
    /// <summary>
    /// Rơi xuống vực (dưới <see cref="killY"/>) thì đưa SON về chỗ đứng vững gần nhất.
    /// Bản tạm cho map thử nghiệm; GĐ2 sẽ thay bằng sát thương môi trường + Đài Hoa Nhụy.
    /// </summary>
    [RequireComponent(typeof(OriMovementController))]
    public class PlayerFallRespawn : MonoBehaviour
    {
        [Tooltip("Độ cao (y) coi như đã rơi xuống vực.")]
        [SerializeField] float killY = -40f;
        [Tooltip("Phải đứng trên nền liên tục bao lâu mới ghi nhớ làm điểm hồi sinh.")]
        [SerializeField] float safeGroundTime = 0.25f;

        OriMovementController _controller;
        Vector2 _safePosition;
        float _groundedTime;

        public Vector2 SafePosition => _safePosition;

        void Awake()
        {
            _controller = GetComponent<OriMovementController>();
            _safePosition = transform.position;
        }

        void FixedUpdate()
        {
            var motor = _controller.Motor;
            if (motor == null) return;

            if (motor.Grounded)
            {
                _groundedTime += Time.fixedDeltaTime;
                if (_groundedTime >= safeGroundTime) _safePosition = transform.position;
            }
            else
            {
                _groundedTime = 0f;
            }

            if (transform.position.y < killY) _controller.Teleport(_safePosition);
        }
    }
}
