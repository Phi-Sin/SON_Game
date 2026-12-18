using UnityEngine;

namespace SON.Player
{
    /// <summary>Input của một bước vật lý (FixedUpdate).</summary>
    public struct MotorInput
    {
        /// <summary>Trục ngang, −1..1.</summary>
        public float MoveX;
        /// <summary>Trục dọc, −1..1 (dùng để ngắm Tidal Bash).</summary>
        public float MoveY;
        /// <summary>Phím nhảy vừa được nhấn kể từ bước trước.</summary>
        public bool JumpPressed;
        /// <summary>Phím nhảy đang được giữ.</summary>
        public bool JumpHeld;
        /// <summary>Phím Dash vừa được nhấn kể từ bước trước.</summary>
        public bool DashPressed;
        /// <summary>Phím Bash vừa được nhấn kể từ bước trước.</summary>
        public bool BashPressed;
        /// <summary>Phím Bash đang được giữ.</summary>
        public bool BashHeld;
        /// <summary>Phím bám tường (Ctrl) đang được giữ.</summary>
        public bool GrabHeld;

        public Vector2 Move => new Vector2(MoveX, MoveY);

        public static MotorInput None => default;
    }

    /// <summary>Kết quả sau khi thân nhân vật di chuyển và va chạm với thế giới.</summary>
    public struct MoveResult
    {
        public Vector2 Position;
        public bool Grounded;
        public bool HitCeiling;
        public bool HitWallLeft;
        public bool HitWallRight;
        /// <summary>Tường đang sát bên sau khi di chuyển: −1 trái, 1 phải, 0 không có.</summary>
        public int WallContact;
        /// <summary>Độ dời ngang do ledge corner correction (0 nếu không có).</summary>
        public float LedgeCorrectionApplied;
        /// <summary>Đi bộ bước lên một bậc thấp trong bước này.</summary>
        public bool SteppedUp;
    }

    /// <summary>
    /// Thân nhân vật trong thế giới. Bản chạy thật là <see cref="KinematicBody"/> (Physics 3D, mặt phẳng Z = 0);
    /// test EditMode dùng bản giả lập không cần Physics.
    /// </summary>
    public interface IMotorBody
    {
        Vector2 Position { get; }
        MoveResult Move(Vector2 delta);
    }
}
