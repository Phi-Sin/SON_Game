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
    /// Đọc Input System trong Update và gom lại cho FixedUpdate, để không nuốt phím
    /// khi khung hình hiển thị nhanh hơn 60 Hz (spec §4.1: jump & action buffering).
    /// </summary>
    public class PlayerInputReader : MonoBehaviour, IMotorInputSource
    {
        [SerializeField] InputActionReference move;
        [SerializeField] InputActionReference jump;
        [SerializeField] InputActionReference dash;
        [SerializeField] InputActionReference bash;
        [SerializeField] InputActionReference grab;

        bool _jumpPressedLatched;
        bool _dashPressedLatched;
        bool _bashPressedLatched;

        /// <summary>Hướng cần trái / WASD hiện tại (đọc thẳng, không gom).</summary>
        public Vector2 MoveValue => move != null && move.action != null ? move.action.ReadValue<Vector2>() : Vector2.zero;

        /// <summary>Khóa di chuyển (bánh xe Ngũ Hành đang mở: cần trái dùng để chọn hệ). Vẫn giữ bám tường.</summary>
        public bool MovementLocked { get; set; }

        void OnEnable()
        {
            Enable(move);
            Enable(jump);
            Enable(dash);
            Enable(bash);
            Enable(grab);
        }

        static void Enable(InputActionReference r) => r?.action?.Enable();

        static bool Pressed(InputActionReference r) => r != null && r.action != null && r.action.WasPressedThisFrame();

        static bool Held(InputActionReference r) => r != null && r.action != null && r.action.IsPressed();

        void Update()
        {
            // Đọc trong Update (không bị slow-motion của Bash làm trễ), gom tới bước vật lý kế tiếp
            if (Pressed(jump)) _jumpPressedLatched = true;
            if (Pressed(dash)) _dashPressedLatched = true;
            if (Pressed(bash)) _bashPressedLatched = true;
        }

        public MotorInput ConsumeFixedInput()
        {
            if (PlayerControl.Blocked)
            {
                _jumpPressedLatched = _dashPressedLatched = _bashPressedLatched = false;
                return PlayerControl.ConsumeScript();
            }
            if (MovementLocked)
            {
                _jumpPressedLatched = _dashPressedLatched = _bashPressedLatched = false;
                return new MotorInput { GrabHeld = Held(grab) };
            }
            Vector2 m = MoveValue;
            var input = new MotorInput
            {
                MoveX = m.x,
                MoveY = m.y,
                JumpPressed = _jumpPressedLatched,
                JumpHeld = Held(jump),
                DashPressed = _dashPressedLatched,
                BashPressed = _bashPressedLatched,
                BashHeld = Held(bash),
                GrabHeld = Held(grab),
            };
            _jumpPressedLatched = false;
            _dashPressedLatched = false;
            _bashPressedLatched = false;
            return input;
        }
    }
}
