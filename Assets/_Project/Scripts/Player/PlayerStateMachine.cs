using System;
using UnityEngine;

namespace SON.Player
{
    /// <summary>Trạng thái của SON (P1-01, P1-07, P1-08).</summary>
    public enum PlayerState
    {
        Idle,
        Run,
        Jump,
        Fall,
        WallCling,
        Dash,
        Bash,
    }

    /// <summary>Ảnh chụp những gì máy trạng thái cần biết về motor ở một bước.</summary>
    public readonly struct PlayerStateContext
    {
        public readonly bool Grounded;
        public readonly Vector2 Velocity;
        public readonly float MoveInput;
        public readonly bool Jumped;
        public readonly bool WallClinging;
        public readonly bool Dashing;
        public readonly bool BashAiming;

        public PlayerStateContext(bool grounded, Vector2 velocity, float moveInput, bool jumped,
            bool wallClinging = false, bool dashing = false, bool bashAiming = false)
        {
            Grounded = grounded;
            Velocity = velocity;
            MoveInput = moveInput;
            Jumped = jumped;
            WallClinging = wallClinging;
            Dashing = dashing;
            BashAiming = bashAiming;
        }

        public static PlayerStateContext From(PlayerMotor motor, float moveInput) =>
            new PlayerStateContext(motor.Grounded, motor.Velocity, moveInput, motor.JumpedThisStep,
                motor.IsWallClinging, motor.IsDashing, motor.IsBashAiming);
    }

    /// <summary>
    /// Máy trạng thái của SON. Motor quyết định vật lý; máy trạng thái suy ra trạng thái
    /// để animation, âm thanh và các kỹ năng (Dash, Bash...) biết nhân vật đang làm gì.
    /// Không cấp phát bộ nhớ mỗi bước.
    /// </summary>
    public class PlayerStateMachine
    {
        const float RunSpeedThreshold = 0.1f;

        public PlayerState Current { get; private set; } = PlayerState.Idle;
        public PlayerState Previous { get; private set; } = PlayerState.Idle;
        public float TimeInState { get; private set; }

        /// <summary>(trạng thái cũ, trạng thái mới).</summary>
        public event Action<PlayerState, PlayerState> StateChanged;

        /// <summary>Trạng thái do kỹ năng ép (Dash, Bash, WallCling); null = tự suy từ motor.</summary>
        PlayerState? _override;

        public void Tick(in PlayerStateContext ctx, float dt)
        {
            PlayerState next = _override ?? Evaluate(ctx);
            if (next != Current)
            {
                Previous = Current;
                Current = next;
                TimeInState = 0f;
                StateChanged?.Invoke(Previous, Current);
            }
            else
            {
                TimeInState += dt;
            }
        }

        /// <summary>Kỹ năng giữ quyền điều khiển trạng thái (vd. Dash trong 0.2 s).</summary>
        public void SetOverride(PlayerState state) => _override = state;

        public void ClearOverride() => _override = null;

        public static PlayerState Evaluate(in PlayerStateContext ctx)
        {
            if (ctx.BashAiming) return PlayerState.Bash;
            if (ctx.Dashing) return PlayerState.Dash;
            if (ctx.WallClinging) return PlayerState.WallCling;
            if (ctx.Grounded)
            {
                bool moving = Mathf.Abs(ctx.Velocity.x) > RunSpeedThreshold || Mathf.Abs(ctx.MoveInput) > 0.01f;
                return moving ? PlayerState.Run : PlayerState.Idle;
            }
            return ctx.Jumped || ctx.Velocity.y > 0f ? PlayerState.Jump : PlayerState.Fall;
        }
    }
}
