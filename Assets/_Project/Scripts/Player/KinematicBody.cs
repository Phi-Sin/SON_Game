using UnityEngine;

namespace SON.Player
{
    /// <summary>
    /// Thân nhân vật kinematic trên mặt phẳng Z = 0 của thế giới 3D (spec §8.2: SON ở Z = 0).
    /// Dùng BoxCast của Physics 3D để va chạm với khối địa hình 3D, tách trục X rồi Y,
    /// kèm ledge corner correction khi đầu chạm mép trần. Không cấp phát bộ nhớ khi chạy.
    /// <see cref="Position"/> là điểm giữa chân.
    /// </summary>
    public class KinematicBody : IMotorBody
    {
        public const float Skin = 0.015f;
        const float GroundProbeDistance = 0.06f;
        const float WallProbeDistance = 0.06f;
        const float HalfDepth = 0.45f;
        const float CorrectionStep = 1f / 16f; // 1 px ở 16 PPU

        readonly Transform _transform;
        readonly LayerMask _mask;
        readonly float _ledgeCorrection;
        Vector2 _size;

        public KinematicBody(Transform transform, Vector2 size, LayerMask mask, float ledgeCorrection)
        {
            _transform = transform;
            _size = size;
            _mask = mask;
            _ledgeCorrection = ledgeCorrection;
        }

        public Vector2 Size => _size;
        public Vector2 Position => _transform.position;

        Vector3 HalfExtents => new Vector3(_size.x * 0.5f - Skin, _size.y * 0.5f - Skin, HalfDepth);

        Vector3 Center(Vector2 feet) => new Vector3(feet.x, feet.y + _size.y * 0.5f, _transform.position.z);

        bool Cast(Vector2 feet, Vector2 dir, float distance, out RaycastHit hit) =>
            Physics.BoxCast(Center(feet), HalfExtents, dir, out hit, Quaternion.identity, distance, _mask,
                QueryTriggerInteraction.Ignore);

        bool Overlaps(Vector2 feet) =>
            Physics.CheckBox(Center(feet), HalfExtents, Quaternion.identity, _mask, QueryTriggerInteraction.Ignore);

        /// <summary>Kiểm tra có nền ngay dưới chân không, không di chuyển.</summary>
        public bool ProbeGround() => Cast(Position, Vector2.down, GroundProbeDistance + Skin, out _);

        /// <summary>Tường sát bên tại vị trí chân <paramref name="feet"/>: −1 trái, 1 phải, 0 không có.</summary>
        public int ProbeWall(Vector2 feet)
        {
            if (Cast(feet, Vector2.right, WallProbeDistance + Skin, out _)) return 1;
            if (Cast(feet, Vector2.left, WallProbeDistance + Skin, out _)) return -1;
            return 0;
        }

        public MoveResult Move(Vector2 delta)
        {
            var result = new MoveResult();
            Vector2 pos = Position;

            // --- Trục X ---
            if (!Mathf.Approximately(delta.x, 0f))
            {
                float dir = Mathf.Sign(delta.x);
                float dist = Mathf.Abs(delta.x);
                if (Cast(pos, new Vector2(dir, 0f), dist + Skin, out RaycastHit hit))
                {
                    dist = Mathf.Max(0f, hit.distance - Skin);
                    if (dir > 0f) result.HitWallRight = true;
                    else result.HitWallLeft = true;
                }
                pos.x += dir * dist;
            }

            // --- Trục Y ---
            if (!Mathf.Approximately(delta.y, 0f))
            {
                float dir = Mathf.Sign(delta.y);
                float dist = Mathf.Abs(delta.y);
                if (Cast(pos, new Vector2(0f, dir), dist + Skin, out RaycastHit hit))
                {
                    if (dir > 0f && TryLedgeCorrection(pos, dist, delta.x, out float shift))
                    {
                        pos.x += shift;
                        pos.y += dist;
                        result.LedgeCorrectionApplied = shift;
                    }
                    else
                    {
                        pos.y += dir * Mathf.Max(0f, hit.distance - Skin);
                        if (dir > 0f) result.HitCeiling = true;
                    }
                }
                else
                {
                    pos.y += delta.y;
                }
            }

            // --- Dò nền và bám đất ---
            if (delta.y <= 0f && Cast(pos, Vector2.down, GroundProbeDistance + Skin, out RaycastHit ground))
            {
                pos.y -= Mathf.Max(0f, ground.distance - Skin);
                result.Grounded = true;
            }

            result.WallContact = ProbeWall(pos);
            _transform.position = new Vector3(pos.x, pos.y, _transform.position.z);
            result.Position = pos;
            return result;
        }

        /// <summary>
        /// Đầu vướng mép trần: thử đẩy ngang từng 1 px tới tối đa <c>_ledgeCorrection</c>,
        /// ưu tiên hướng đang di chuyển. Thành công khi vị trí mới không chồng lấn và đường lên thông.
        /// </summary>
        bool TryLedgeCorrection(Vector2 pos, float upDistance, float moveX, out float shift)
        {
            shift = 0f;
            if (_ledgeCorrection <= 0f) return false;
            float first = moveX < 0f ? -1f : 1f;

            for (float step = CorrectionStep; step <= _ledgeCorrection + 1e-4f; step += CorrectionStep)
            {
                if (CanShift(pos, first * step, upDistance)) { shift = first * step; return true; }
                if (CanShift(pos, -first * step, upDistance)) { shift = -first * step; return true; }
            }
            return false;
        }

        bool CanShift(Vector2 pos, float dx, float upDistance)
        {
            var shifted = new Vector2(pos.x + dx, pos.y);
            return !Overlaps(shifted) && !Cast(shifted, Vector2.up, upDistance + Skin, out _);
        }
    }
}
