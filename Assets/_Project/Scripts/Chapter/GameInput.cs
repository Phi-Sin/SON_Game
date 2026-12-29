using UnityEngine;
using UnityEngine.InputSystem;

namespace SON.Chapter
{
    /// <summary>Phím của menu, hội thoại và các nút phụ. Việc đổi phím được thì đọc qua <see cref="KeyMap"/>; phím menu cố định thì đọc thẳng.</summary>
    public static class GameInput
    {
        static Keyboard K => Keyboard.current;
        static Gamepad G => Gamepad.current;

        public static bool Pause => (K != null && K.escapeKey.wasPressedThisFrame) || (G != null && G.startButton.wasPressedThisFrame);
        public static bool Interact => KeyMap.Pressed(GameAct.Interact);
        public static bool Flask => KeyMap.Pressed(GameAct.Flask);
        public static bool Submit => (K != null && (K.enterKey.wasPressedThisFrame || K.numpadEnterKey.wasPressedThisFrame || K.spaceKey.wasPressedThisFrame || K.jKey.wasPressedThisFrame)) || Interact && !KeyMap.Pad
                                     || (G != null && G.buttonSouth.wasPressedThisFrame) || Click;
        /// <summary>Xác nhận trong menu: chuột do nút tự lo.</summary>
        public static bool MenuSubmit => (K != null && (K.enterKey.wasPressedThisFrame || K.numpadEnterKey.wasPressedThisFrame || K.spaceKey.wasPressedThisFrame)) || Interact && !KeyMap.Pad
                                         || (G != null && G.buttonSouth.wasPressedThisFrame);
        public static bool Cancel => (K != null && K.escapeKey.wasPressedThisFrame) || (G != null && G.buttonEast.wasPressedThisFrame);
        public static bool Click => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static bool Up => (K != null && (K.upArrowKey.wasPressedThisFrame || K.wKey.wasPressedThisFrame)) || (G != null && (G.dpad.up.wasPressedThisFrame || G.leftStick.up.wasPressedThisFrame));
        public static bool Down => (K != null && (K.downArrowKey.wasPressedThisFrame || K.sKey.wasPressedThisFrame)) || (G != null && (G.dpad.down.wasPressedThisFrame || G.leftStick.down.wasPressedThisFrame));
        public static bool Left => (K != null && (K.leftArrowKey.wasPressedThisFrame || K.aKey.wasPressedThisFrame)) || (G != null && (G.dpad.left.wasPressedThisFrame || G.leftStick.left.wasPressedThisFrame));
        public static bool Right => (K != null && (K.rightArrowKey.wasPressedThisFrame || K.dKey.wasPressedThisFrame)) || (G != null && (G.dpad.right.wasPressedThisFrame || G.leftStick.right.wasPressedThisFrame));
        /// <summary>Giữ để bỏ qua cutscene.</summary>
        public static bool SkipHeld => (K != null && (K.escapeKey.isPressed || K.tabKey.isPressed)) || (G != null && G.buttonEast.isPressed);
        /// <summary>Phím 1..4 (key 0..3): dùng đồ nghề, hoặc gán đồ nghề trong màn chế tạo.</summary>
        public static bool Quick(int key) => KeyMap.Pressed(GameAct.Tool1 + key);
        /// <summary>Nện búa trong thử thách rèn Kim: đúng phím đánh.</summary>
        public static bool Strike => KeyMap.Pressed(GameAct.Attack) || Click;
        public static bool Map => KeyMap.Pressed(GameAct.Map);
        /// <summary>Hỏi Lép xem nên làm gì tiếp.</summary>
        public static bool Ask => KeyMap.Pressed(GameAct.Ask);
        public static bool JumpPressed => KeyMap.Pressed(GameAct.Jump);
        public static bool DashPressed => KeyMap.Pressed(GameAct.Dash);
        public static bool PadNext => G != null && G.dpad.left.wasPressedThisFrame;
        public static bool PadUse => G != null && G.dpad.right.wasPressedThisFrame;
        // màn chế tạo
        public static bool NextTab => (K != null && K.tabKey.wasPressedThisFrame) || (G != null && G.rightShoulder.wasPressedThisFrame);
        public static bool PreviousTab => G != null && G.leftShoulder.wasPressedThisFrame;
        public static bool EquipPick => (K != null && K.rKey.wasPressedThisFrame) || (G != null && G.buttonWest.wasPressedThisFrame);
        public static bool InlayPick => (K != null && K.eKey.wasPressedThisFrame) || (G != null && G.buttonNorth.wasPressedThisFrame);
    }
}
