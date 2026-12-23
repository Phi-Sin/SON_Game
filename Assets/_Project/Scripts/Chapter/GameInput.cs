using UnityEngine;
using UnityEngine.InputSystem;

namespace SON.Chapter
{
    /// <summary>Phím của menu, hội thoại và các nút phụ (tạm dừng, bình hoa, tương tác), đọc thẳng từ bàn phím / tay cầm.</summary>
    public static class GameInput
    {
        static Keyboard K => Keyboard.current;
        static Gamepad G => Gamepad.current;

        public static bool Pause => (K != null && K.escapeKey.wasPressedThisFrame) || (G != null && G.startButton.wasPressedThisFrame);
        public static bool Interact => (K != null && K.fKey.wasPressedThisFrame) || (G != null && G.dpad.up.wasPressedThisFrame);
        public static bool Flask => (K != null && K.rKey.wasPressedThisFrame) || (G != null && G.dpad.down.wasPressedThisFrame);
        public static bool Submit => (K != null && (K.enterKey.wasPressedThisFrame || K.numpadEnterKey.wasPressedThisFrame || K.spaceKey.wasPressedThisFrame || K.fKey.wasPressedThisFrame || K.jKey.wasPressedThisFrame))
                                     || (G != null && G.buttonSouth.wasPressedThisFrame) || Click;
        /// <summary>Xác nhận trong menu: chuột do nút tự lo.</summary>
        public static bool MenuSubmit => (K != null && (K.enterKey.wasPressedThisFrame || K.numpadEnterKey.wasPressedThisFrame || K.spaceKey.wasPressedThisFrame || K.fKey.wasPressedThisFrame))
                                         || (G != null && G.buttonSouth.wasPressedThisFrame);
        public static bool Cancel => (K != null && K.escapeKey.wasPressedThisFrame) || (G != null && G.buttonEast.wasPressedThisFrame);
        public static bool Click => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static bool Up => (K != null && (K.upArrowKey.wasPressedThisFrame || K.wKey.wasPressedThisFrame)) || (G != null && (G.dpad.up.wasPressedThisFrame || G.leftStick.up.wasPressedThisFrame));
        public static bool Down => (K != null && (K.downArrowKey.wasPressedThisFrame || K.sKey.wasPressedThisFrame)) || (G != null && (G.dpad.down.wasPressedThisFrame || G.leftStick.down.wasPressedThisFrame));
        public static bool Left => (K != null && (K.leftArrowKey.wasPressedThisFrame || K.aKey.wasPressedThisFrame)) || (G != null && (G.dpad.left.wasPressedThisFrame || G.leftStick.left.wasPressedThisFrame));
        public static bool Right => (K != null && (K.rightArrowKey.wasPressedThisFrame || K.dKey.wasPressedThisFrame)) || (G != null && (G.dpad.right.wasPressedThisFrame || G.leftStick.right.wasPressedThisFrame));
        /// <summary>Giữ để bỏ qua cutscene.</summary>
        public static bool SkipHeld => (K != null && (K.escapeKey.isPressed || K.tabKey.isPressed)) || (G != null && G.buttonEast.isPressed);
        public static bool UsingGamepad => G != null && G.wasUpdatedThisFrame;
    }
}
