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
        /// <summary>Bệ mỏng một chiều (layer OneWay): chỉ chặn khi rơi xuống từ phía trên. Vật lý tự bỏ qua bệ đang chồng lấn sẵn.</summary>
        readonly LayerMask _downMask;
        float _dropTimer;
        readonly float _ledgeCorrection;
        readonly float _stepHeight;
        Vector2 _size;

        public KinematicBody(Transform transform, Vector2 size, LayerMask mask, float ledgeCorrection, float stepHeight = 0f)
        {
            _transform = transform;
            _size = size;
            _mask = mask & ~WorldLayers.OneWayMask;
            _downMask = (mask & (1 << WorldLayers.World)) != 0 ? mask | WorldLayers.OneWayMask : (int)mask;
            _ledgeCorrection = ledgeCorrection;
            _stepHeight = Mathf.Clamp(stepHeight, 0f, size.y * 0.25f);
        }

        public Vector2 Size => _size;
        public Vector2 Position => _transform.position;

        Vector3 HalfExtents => new Vector3(_size.x * 0.5f - Skin, _size.y * 0.5f - Skin, HalfDepth);

        Vector3 Center(Vector2 feet) => new Vector3(feet.x, feet.y + _size.y * 0.5f, _transform.position.z);

        /// <summary>Đang đứng trên va chạm nào (null khi trên không). Dùng cho bệ di động, bệ rơi.</summary>
        public Collider Ground { get; private set; }
        public bool OnOneWay => Ground != null && Ground.gameObject.layer == WorldLayers.OneWay;

        /// <summary>Tụt xuống qua bệ mỏng đang đứng trong <paramref name="seconds"/> giây.</summary>
        public void DropThrough(float seconds) => _dropTimer = seconds;

        public void Tick(float dt) { if (_dropTimer > 0f) _dropTimer -= dt; }

        bool Cast(Vector2 feet, Vector2 dir, float distance, out RaycastHit hit) =>
            Physics.BoxCast(Center(feet), HalfExtents, dir, out hit, Quaternion.identity, distance,
                dir.y < 0f && _dropTimer <= 0f ? _downMask : _mask, QueryTriggerInteraction.Ignore);

        bool Overlaps(Vector2 feet) =>
            Physics.CheckBox(Center(feet), HalfExtents, Quaternion.identity, _mask, QueryTriggerInteraction.Ignore);

        /// <summary>Kiểm tra có nền ngay dưới chân không, không di chuyển.</summary>
        public bool ProbeGround() => Cast(Position, Vector2.down, GroundProbeDistance + Skin, out _);

        /// <summary>Hộp va chạm bỏ phần dưới cao <paramref name="raise"/> (để bậc thấp không tính là tường).</summary>
        bool CastRaised(Vector2 feet, Vector2 dir, float distance, float raise)
        {
            if (raise <= 0f) return Cast(feet, dir, distance, out _);
            Vector3 half = HalfExtents;
            half.y -= raise * 0.5f;
            Vector3 center = Center(feet);
            center.y += raise * 0.5f;
            return Physics.BoxCast(center, half, dir, out _, Quaternion.identity, distance, _mask,
                QueryTriggerInteraction.Ignore);
        }

        /// <summary>Tường sát bên tại vị trí chân <paramref name="feet"/>: −1 trái, 1 phải, 0 không có. Bậc thấp hơn bước chân không tính.</summary>
        public int ProbeWall(Vector2 feet)
        {
            if (CastRaised(feet, Vector2.right, WallProbeDistance + Skin, _stepHeight)) return 1;
            if (CastRaised(feet, Vector2.left, WallProbeDistance + Skin, _stepHeight)) return -1;
            return 0;
        }

        public MoveResult Move(Vector2 delta)
        {
            var result = new MoveResult();
            Vector2 pos = Position;
            bool canStep = _stepHeight > 0f && delta.y <= 0f && ProbeGround();

            // --- Trục X ---
            if (!Mathf.Approximately(delta.x, 0f))
            {
                float dir = Mathf.Sign(delta.x);
                float dist = Mathf.Abs(delta.x);
                if (Cast(pos, new Vector2(dir, 0f), dist + Skin, out RaycastHit hit))
                {
                    float blocked = Mathf.Max(0f, hit.distance - Skin);
                    if (canStep && TryStepUp(ref pos, dir, dist, blocked))
                    {
                        result.SteppedUp = true;
                        dist = 0f;
                    }
                    else
                    {
                        dist = blocked;
                        if (dir > 0f) result.HitWallRight = true;
                        else result.HitWallLeft = true;
                    }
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
            // Đang đứng đất thì bám xuống cả bậc thấp (đi xuống cầu thang không bị rơi lắt nhắt)
            float snap = canStep ? Mathf.Max(GroundProbeDistance, _stepHeight) : GroundProbeDistance;
            if (delta.y <= 0f && Cast(pos, Vector2.down, snap + Skin, out RaycastHit ground))
            {
                pos.y -= Mathf.Max(0f, ground.distance - Skin);
                result.Grounded = true;
                Ground = ground.collider;
            }
            else Ground = null;

            result.WallContact = ProbeWall(pos);
            _transform.position = new Vector3(pos.x, pos.y, _transform.position.z);
            result.Position = pos;
            return result;
        }

        /// <summary>
        /// Vướng bậc thấp khi đang đứng đất: nhấc lên tối đa <c>_stepHeight</c>, đi tiếp phần còn lại rồi hạ xuống mặt bậc.
        /// Chỉ nhận khi đi được xa hơn so với lúc bị chặn và đặt chân được lên nền.
        /// </summary>
        bool TryStepUp(ref Vector2 pos, float dir, float dist, float blocked)
        {
            var lifted = new Vector2(pos.x, pos.y + _stepHeight);
            if (Cast(pos, Vector2.up, _stepHeight + Skin, out _) || Overlaps(lifted)) return false;
            float go = dist;
            if (Cast(lifted, new Vector2(dir, 0f), dist + Skin, out RaycastHit hit)) go = Mathf.Max(0f, hit.distance - Skin);
            if (go <= blocked + 1e-4f) return false;
            lifted.x += dir * go;
            if (!Cast(lifted, Vector2.down, _stepHeight + Skin, out RaycastHit floor)) return false;
            lifted.y -= Mathf.Max(0f, floor.distance - Skin);
            pos = lifted;
            return true;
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
