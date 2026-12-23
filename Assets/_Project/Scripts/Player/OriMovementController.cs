using UnityEngine;

namespace SON.Player
{
    /// <summary>
    /// Bộ điều khiển di chuyển của SON (P1-02): chạy <see cref="PlayerMotor"/> trong FixedUpdate 60 Hz,
    /// va chạm qua <see cref="KinematicBody"/>, cập nhật <see cref="PlayerStateMachine"/>,
    /// và nội suy phần hình ảnh trong Update để mượt trên màn hình 120/144 Hz.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    public class OriMovementController : MonoBehaviour
    {
        [SerializeField] MovementTuningSO tuning;
        [Tooltip("Các layer mà SON va chạm (địa hình). Không chọn layer Player.")]
        [SerializeField] LayerMask collisionMask = ~0;
        [Tooltip("Nguồn input; để trống sẽ tự tìm PlayerInputReader trên cùng GameObject.")]
        [SerializeField] PlayerInputReader inputReader;
        [Tooltip("Phần hình ảnh (sprite/mesh) được nội suy giữa các bước vật lý.")]
        [SerializeField] Transform visual;

        PlayerMotor _motor;
        TidalBash _bash;
        VineGrapple _grapple;
        bool _bashUnlocked = true;
        KinematicBody _body;
        IMotorInputSource _input;
        Vector3 _previousPosition;
        Vector3 _currentPosition;
        Vector3 _visualOffset;

        public PlayerMotor Motor => _motor;
        public TidalBash Bash => _bash;
        public VineGrapple Grapple => _grapple;
        public KinematicBody Body => _body;
        public PlayerStateMachine StateMachine { get; } = new PlayerStateMachine();
        public MovementTuningSO Tuning => tuning;
        public LayerMask CollisionMask => collisionMask;
        /// <summary>Phần hình ảnh (để nhấp nháy khi bất tử, ẩn khi ngã xuống).</summary>
        public Transform Visual => visual;


        void OnDisable()
        {
            _bash?.Cancel(_motor);
            _grapple?.Cancel(_motor);
        }

        /// <summary>Tidal Bash đã mở khóa chưa (PlayerAbilities, P3-04: bản chính thức, chạy cả bản phát hành).</summary>
        public void SetBashUnlocked(bool unlocked)
        {
            _bashUnlocked = unlocked;
            if (_bash == null) return;
            _bash.Enabled = unlocked;
            if (!_bash.Enabled) _bash.Cancel(_motor);
        }

        /// <summary>Thay nguồn input (test, cutscene, replay).</summary>
        public void SetInputSource(IMotorInputSource source) => _input = source;

        /// <summary>Gán thông số khi tạo nhân vật bằng code (test, công cụ).</summary>
        public void Configure(MovementTuningSO movementTuning, LayerMask mask)
        {
            tuning = movementTuning;
            collisionMask = mask;
            Initialize();
        }

        void Awake()
        {
            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();
            if (_input == null) _input = inputReader;
            if (tuning != null) Initialize();
        }

        void Initialize()
        {
            _body = new KinematicBody(transform, tuning.colliderSize, collisionMask, tuning.ledgeCorrection, tuning.stepHeight);
            _motor = new PlayerMotor(tuning);
            _bash = new TidalBash(tuning, BashTarget.Query) { Enabled = _bashUnlocked };
            _grapple = new VineGrapple(tuning, GrappleAnchor.Query, collisionMask);
            _motor.Reset(transform.position, _body.ProbeGround());
            _previousPosition = _currentPosition = transform.position;
            if (visual != null) _visualOffset = visual.position - transform.position;
        }

        /// <summary>Đặt nhân vật tới vị trí mới, xóa vận tốc (spawn, hồi sinh, dịch chuyển).</summary>
        public void Teleport(Vector2 feetPosition)
        {
            Vector3 old = transform.position;
            transform.position = new Vector3(feetPosition.x, feetPosition.y, old.z);
            Physics.SyncTransforms();
            _bash?.Cancel(_motor);
            _grapple?.Cancel(_motor);
            _motor?.Reset(feetPosition, _body != null && _body.ProbeGround());
            _previousPosition = _currentPosition = transform.position;
            if (visual != null) visual.position = transform.position + _visualOffset;
            Teleported?.Invoke(transform.position - old);
        }

        /// <summary>Bệ di động chở SON đi thêm <paramref name="delta"/> (gọi trong FixedUpdate, trước bước của SON).</summary>
        public void Carry(Vector2 delta)
        {
            if (_body == null || delta == Vector2.zero) return;
            transform.position += (Vector3)delta;
            Physics.SyncTransforms();
        }

        /// <summary>Phát sau khi dịch chuyển tức thời, kèm độ dời (để camera nhảy theo, không lướt qua cả map).</summary>
        public event System.Action<Vector3> Teleported;

        void FixedUpdate()
        {
            if (_motor == null) return;
            float dt = Time.fixedDeltaTime;
            MotorInput input = _input != null ? _input.ConsumeFixedInput() : MotorInput.None;

            float realDt = Time.timeScale > 0f ? dt / Time.timeScale : dt;
            Vector2 center = (Vector2)transform.position + Vector2.up * (tuning.colliderSize.y * 0.5f);
            EnvironmentSample env = EnvironmentVolume.Sample(center);
            _motor.SetEnvironment(env);
            _bash.Tick(input, _motor, center, realDt);
            bool bashFirst = _bash.Enabled && (_bash.IsAiming || _bash.LaunchedThisStep || _bash.Candidate != null);
            _grapple.Tick(input, _motor, center, dt, bashFirst);

            // Xuống + Nhảy khi đứng trên bệ mỏng: tụt xuống dưới
            _body.Tick(dt);
            if (input.JumpPressed && input.MoveY < -0.5f && _motor.Grounded && _body.OnOneWay)
            {
                input.JumpPressed = false;
                _body.DropThrough(0.22f);
            }

            Vector2 delta = _motor.Step(input, dt);
            MoveResult result = _body.Move(_motor.IsDashing ? delta : delta + env.Push * dt);
            _motor.ApplyResult(result);
            StateMachine.Tick(PlayerStateContext.From(_motor, input.MoveX), dt);

            _previousPosition = _currentPosition;
            _currentPosition = transform.position;
        }

        void LateUpdate()
        {
            if (visual == null || _motor == null) return;
            float alpha = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
            visual.position = Vector3.Lerp(_previousPosition, _currentPosition, alpha) + _visualOffset;
            Vector3 scale = visual.localScale;
            scale.x = Mathf.Abs(scale.x) * _motor.Facing;
            visual.localScale = scale;
        }

        void OnDrawGizmos()
        {
            if (tuning == null) return;
            Gizmos.color = _motor != null && _motor.Grounded ? Color.green : Color.cyan;
            Vector3 size = new Vector3(tuning.colliderSize.x, tuning.colliderSize.y, 0.9f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * size.y * 0.5f, size);
        }
    }
}
