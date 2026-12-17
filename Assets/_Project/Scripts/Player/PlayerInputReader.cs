using UnityEngine;
using UnityEngine.InputSystem;

namespace SON.Player
{
    /// <summary>Nguồn input cho motor, đọc một lần mỗi bước FixedUpdate.</summary>
    public interface IMotorInputSource
    {
        MotorInput ConsumeFixedInput();
    }

    /// <summary>
    /// Đọc Input System trong Update và gom lại cho FixedUpdate, để không nuốt phím nhảy
    /// khi khung hình hiển thị nhanh hơn 60 Hz (spec §4.1: jump buffering).
    /// </summary>
    public class PlayerInputReader : MonoBehaviour, IMotorInputSource
    {
        [SerializeField] InputActionReference move;
        [SerializeField] InputActionReference jump;

        bool _jumpPressedLatched;

        void OnEnable()
        {
            move?.action?.Enable();
            jump?.action?.Enable();
        }

        void Update()
        {
            if (jump != null && jump.action != null && jump.action.WasPressedThisFrame())
                _jumpPressedLatched = true;
        }

        public MotorInput ConsumeFixedInput()
        {
            var input = new MotorInput
            {
                MoveX = move != null && move.action != null ? move.action.ReadValue<Vector2>().x : 0f,
                JumpPressed = _jumpPressedLatched,
                JumpHeld = jump != null && jump.action != null && jump.action.IsPressed(),
            };
            _jumpPressedLatched = false;
            return input;
        }
    }
}
