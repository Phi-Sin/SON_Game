using System;
using SON.Core;
using SON.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SON.Combat
{
    /// <summary>
    /// Chiến đấu của SON (GĐ2): hệ đang cầm (<see cref="ElementalStance"/>), đòn cơ bản theo hệ, chuỗi Tương Sinh
    /// (<see cref="SynergyTracker"/>) và 5 phản ứng. Đổi hệ: phím 1–5 (theo vòng Tương Sinh), Q/E hoặc LB/RB xoay vòng,
    /// giữ Tab / LT mở bánh xe Ngũ Hành (làm chậm 70%). LT chỉ mở bánh xe khi không có mục tiêu Tidal Bash trong tầm.
    /// Combo 3 nhịp, kỹ năng nguyên tố và tuyệt kỹ làm ở P2-07..08; nhận sát thương ở P2-12.
    /// </summary>
    [RequireComponent(typeof(OriMovementController))]
    public class PlayerCombat : MonoBehaviour
    {
        [SerializeField] CombatTuningSO tuning;
        [SerializeField] ElementType startElement = ElementType.Hoa;
        [Tooltip("Bản thử: mở cả 5 hệ. Khi có SaveSystem (P4-01) sẽ đọc từ save.")]
        [SerializeField] bool unlockAllElements = true;

        [Header("Input")]
        [SerializeField] InputActionReference attack;
        [SerializeField] InputActionReference elementPrevious;
        [SerializeField] InputActionReference elementNext;
        [SerializeField] InputActionReference elementWheel;
        [Tooltip("Phím 1–5: Mộc, Hỏa, Thổ, Kim, Thủy (thứ tự vòng Tương Sinh).")]
        [SerializeField] InputActionReference[] elementSlots = new InputActionReference[5];

        [Header("Hình giữ chỗ")]
        [Tooltip("Vệt chém tạm (quad), tô màu hệ.")]
        [SerializeField] Renderer slash;
        [Tooltip("Prefab giọt sương (BashTarget) cho phản ứng Ngưng Sương Hồi Năng.")]
        [SerializeField] BashTarget dewPrefab;

        const float AttackBuffer = 0.12f;
        const float SlashTime = 0.12f;
        const int DewPoolSize = 3;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        readonly CombatTarget[] _hits = new CombatTarget[16];
        readonly BashTarget[] _dews = new BashTarget[DewPoolSize];
        readonly float[] _dewExpire = new float[DewPoolSize];
        OriMovementController _controller;
        PlayerInputReader _reader;
        MaterialPropertyBlock _block;
        float _attackBuffer;
        float _slashTimer;
        bool _wheelFromBashButton;

        public CombatTuningSO Tuning => tuning;
        public ElementalStance Stance { get; private set; }
        public SynergyTracker Synergy { get; private set; }
        public PlayerVitals Vitals { get; private set; }
        public float AttackCooldown { get; private set; }
        public bool WheelOpen { get; private set; }
        public ElementType WheelPick { get; private set; }
        /// <summary>Tinh Luyện Bạc Sắc đang chờ đòn Kim kế tiếp.</summary>
        public bool TemperedEdgeReady { get; private set; }
        public Rect LastAttackArea { get; private set; }

        /// <summary>Phản ứng Tương Sinh vừa kích (phản ứng, vị trí mục tiêu).</summary>
        public event Action<SynergyReaction, Vector3> ReactionTriggered;

        /// <summary>Cấu hình bằng code (test).</summary>
        public void Configure(CombatTuningSO combatTuning)
        {
            tuning = combatTuning;
            Initialize();
        }

        void Awake()
        {
            _controller = GetComponent<OriMovementController>();
            _reader = GetComponent<PlayerInputReader>();
            _block = new MaterialPropertyBlock();
            if (tuning != null) Initialize();
            if (slash != null) slash.enabled = false;
        }

        void Initialize()
        {
            Stance = new ElementalStance(startElement, unlockAllElements ? Elements.AllMask : Elements.Bit(startElement));
            Synergy = new SynergyTracker(tuning.synergyWindow);
            Vitals = new PlayerVitals(tuning.playerMaxHp, tuning.playerMaxSpirit);
        }

        void OnEnable()
        {
            Enable(attack);
            Enable(elementPrevious);
            Enable(elementNext);
            Enable(elementWheel);
            if (elementSlots != null) foreach (var s in elementSlots) Enable(s);
        }

        void OnDisable()
        {
            if (WheelOpen) CloseWheel(false);
        }

        static void Enable(InputActionReference r) => r?.action?.Enable();
        static bool Pressed(InputActionReference r) => r != null && r.action != null && r.action.WasPressedThisFrame();
        static bool Released(InputActionReference r) => r != null && r.action != null && r.action.WasReleasedThisFrame();

        void Update()
        {
            if (Stance == null) return;
            float dt = Time.deltaTime;
            Vitals.Tick(dt);
            if (AttackCooldown > 0f) AttackCooldown -= dt;
            if (_attackBuffer > 0f) _attackBuffer -= Time.unscaledDeltaTime;
            UpdateDews();
            UpdateSlash(dt);

            ReadElementInput();
            UpdateWheel();

            if (Pressed(attack)) _attackBuffer = AttackBuffer;
            if (_attackBuffer > 0f && CanAttack)
            {
                _attackBuffer = 0f;
                Attack();
            }
        }

        bool CanAttack => AttackCooldown <= 0f && !WheelOpen && (_controller.Bash == null || !_controller.Bash.IsAiming);

        void ReadElementInput()
        {
            if (WheelOpen) return;
            if (Pressed(elementNext)) Stance.Cycle(+1);
            if (Pressed(elementPrevious)) Stance.Cycle(-1);
            if (elementSlots == null) return;
            for (int i = 0; i < elementSlots.Length; i++)
                if (Pressed(elementSlots[i])) Stance.SelectSlot(i);
        }

        // ---------- Bánh xe Ngũ Hành ----------

        void UpdateWheel()
        {
            if (elementWheel == null || elementWheel.action == null) return;
            if (!WheelOpen && elementWheel.action.WasPressedThisFrame())
            {
                // LT dùng chung với Tidal Bash: có giọt sương trong tầm thì nhường cho Bash
                TidalBash bash = _controller.Bash;
                bool bashBusy = bash != null && bash.Enabled && (bash.IsAiming || bash.Candidate != null);
                if (!bashBusy) OpenWheel();
            }
            if (!WheelOpen) return;

            WheelPick = ElementWheel.Pick(_reader != null ? Vector2.ClampMagnitude(_reader.MoveValue, 1f) : Vector2.zero, tuning.wheelDeadZone);
            if (!elementWheel.action.IsPressed()) CloseWheel(true);
        }

        public void OpenWheel()
        {
            WheelOpen = true;
            WheelPick = ElementType.None;
            TimeScaleService.SetSlowMotion(tuning.wheelTimeScale);
            if (_reader != null) _reader.MovementLocked = true;
        }

        public void CloseWheel(bool apply)
        {
            WheelOpen = false;
            TimeScaleService.ClearSlowMotion();
            if (_reader != null) _reader.MovementLocked = false;
            if (apply && WheelPick != ElementType.None) Stance.Select(WheelPick);
            WheelPick = ElementType.None;
        }

        // ---------- Đòn đánh ----------

        /// <summary>Chém một nhát trước mặt bằng hệ đang cầm. Trả về số mục tiêu trúng.</summary>
        public int Attack()
        {
            if (Stance == null) return 0;
            ElementType e = Stance.Current;
            int facing = _controller.Motor != null ? _controller.Motor.Facing : 1;
            Vector2 body = _controller.Tuning != null ? _controller.Tuning.colliderSize : new Vector2(1f, 3f);

            bool tempered = TemperedEdgeReady && e == ElementType.Kim;
            Vector2 reach = tuning.basicReach;
            if (tempered) reach.x *= tuning.temperedReachMultiplier;

            Vector2 feet = transform.position;
            float x0 = facing > 0 ? feet.x + body.x * 0.5f - 0.3f : feet.x - body.x * 0.5f + 0.3f - reach.x;
            var area = new Rect(x0, feet.y + body.y * 0.5f - reach.y * 0.5f, reach.x, reach.y);
            LastAttackArea = area;
            AttackCooldown = tuning.basicCooldown;
            ShowSlash(area, e);

            int n = CombatTarget.Overlap(area, _hits);
            if (n == 0) return 0;
            if (tempered) TemperedEdgeReady = false;

            float crit = tuning.baseCritChance + (tempered ? tuning.temperedCritBonus : 0f);
            bool shattered = false;
            for (int i = 0; i < n; i++)
            {
                bool isCrit = UnityEngine.Random.value < crit;
                float dmg = tuning.basicDamage * (isCrit ? tuning.critMultiplier : 1f);
                shattered |= _hits[i].TakeHit(e, dmg, isCrit).Shattered;
            }
            if (!shattered) HitstopService.Light();
            Vitals.GainSpirit(tuning.spiritPerHit);

            SynergyReaction reaction = Synergy.RegisterHit(e, Time.time);
            if (reaction != SynergyReaction.None) ApplyReaction(reaction, n);
            return n;
        }

        void ApplyReaction(SynergyReaction reaction, int hitCount)
        {
            Vector3 at = _hits[0].Center;
            switch (reaction)
            {
                case SynergyReaction.Wildfire:
                {
                    float r2 = tuning.wildfireRadius * tuning.wildfireRadius;
                    var all = CombatTarget.Active;
                    for (int i = 0; i < all.Count; i++)
                    {
                        if (((Vector3)all[i].Center - at).sqrMagnitude <= r2)
                            all[i].ApplyBurn(tuning.wildfireDps, tuning.wildfireDuration);
                    }
                    break;
                }
                case SynergyReaction.MagmaForge:
                    Vitals.AddShield(Vitals.MaxHp * tuning.magmaShieldPercent, tuning.magmaShieldDuration);
                    for (int i = 0; i < hitCount; i++) _hits[i].ApplySlow(tuning.magmaSlow, tuning.magmaSlowDuration);
                    Feed(FeedKind.Shield, Vitals.MaxHp * tuning.magmaShieldPercent);
                    break;
                case SynergyReaction.TemperedEdge:
                    TemperedEdgeReady = true;
                    break;
                case SynergyReaction.Condense:
                    Vitals.GainSpirit(Vitals.MaxSpirit * tuning.condenseSpiritPercent);
                    SpawnDew(at + Vector3.up * 2.2f);
                    Feed(FeedKind.Spirit, Vitals.MaxSpirit * tuning.condenseSpiritPercent);
                    break;
                case SynergyReaction.BloomMend:
                    Vitals.Heal(Vitals.MaxHp * tuning.bloomHealPercent);
                    for (int i = 0; i < hitCount; i++) _hits[i].ApplyRoot(tuning.bloomRoot);
                    Feed(FeedKind.Heal, Vitals.MaxHp * tuning.bloomHealPercent);
                    break;
            }

            CombatFeed.Push(new FeedEntry { Position = at + Vector3.up * 2.5f, Kind = FeedKind.Reaction, Reaction = reaction, Time = Time.time });
            ReactionTriggered?.Invoke(reaction, at);
        }

        void Feed(FeedKind kind, float value) =>
            CombatFeed.Push(new FeedEntry { Position = transform.position + Vector3.up * 3.6f, Kind = kind, Value = value, Time = Time.time });

        // ---------- Hình giữ chỗ ----------

        void ShowSlash(Rect area, ElementType e)
        {
            if (slash == null) return;
            slash.transform.position = new Vector3(area.center.x, area.center.y, transform.position.z - 0.6f);
            slash.transform.localScale = new Vector3(area.width, area.height * 0.7f, 1f);
            Color c = Elements.Color(e);
            c.a = 0.8f;
            _block.SetColor(BaseColorId, c);
            slash.SetPropertyBlock(_block);
            slash.enabled = true;
            _slashTimer = SlashTime;
        }

        void UpdateSlash(float dt)
        {
            if (slash == null || _slashTimer <= 0f) return;
            _slashTimer -= dt;
            if (_slashTimer <= 0f) slash.enabled = false;
        }

        void SpawnDew(Vector3 position)
        {
            if (dewPrefab == null) return;
            int slot = 0;
            for (int i = 0; i < DewPoolSize; i++)
            {
                if (_dews[i] == null || !_dews[i].gameObject.activeSelf) { slot = i; break; }
                if (_dewExpire[i] < _dewExpire[slot]) slot = i;
            }
            if (_dews[slot] == null) _dews[slot] = Instantiate(dewPrefab);
            _dews[slot].gameObject.SetActive(true);
            _dews[slot].Place(position);
            _dewExpire[slot] = Time.time + tuning.condenseDewLifetime;
        }

        void UpdateDews()
        {
            for (int i = 0; i < DewPoolSize; i++)
                if (_dews[i] != null && _dews[i].gameObject.activeSelf && Time.time >= _dewExpire[i])
                    _dews[i].gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            for (int i = 0; i < DewPoolSize; i++)
                if (_dews[i] != null) Destroy(_dews[i].gameObject);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.3f, 0.8f);
            Rect a = LastAttackArea;
            Gizmos.DrawWireCube(new Vector3(a.center.x, a.center.y, 0f), new Vector3(a.width, a.height, 0.2f));
        }
    }
}
