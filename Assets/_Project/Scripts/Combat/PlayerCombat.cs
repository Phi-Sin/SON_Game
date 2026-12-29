using System;
using SON.Core;
using SON.Player;
using SON.VFX;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SON.Combat
{
    /// <summary>
    /// Chiến đấu của SON (GĐ2): hệ đang cầm (<see cref="ElementalStance"/>), combo thường 3 nhịp theo bộ chiêu của hệ
    /// (<see cref="ElementMovesetSO"/>), Kỹ năng Nguyên Tố (K / Y, tiêu Spirit), Tuyệt kỹ Lõi (U / RT, tiêu 100% Nộ Hoa),
    /// chuỗi Tương Sinh (<see cref="SynergyTracker"/>) và 5 phản ứng. Đổi hệ: phím 1–5 (theo vòng Tương Sinh),
    /// Q/E hoặc LB/RB xoay vòng, giữ Tab / LT mở bánh xe Ngũ Hành (làm chậm 70%). LT chỉ mở bánh xe khi không có
    /// mục tiêu Tidal Bash trong tầm; RT là Tuyệt kỹ khi không sát tường (sát tường thì RT là bám tường).
    /// Hiệu ứng: sprite sheet pixelfx qua <see cref="CombatFx"/> / <see cref="VfxPool"/>. Nhận sát thương ở P2-12.
    /// </summary>
    [RequireComponent(typeof(OriMovementController))]
    public partial class PlayerCombat : MonoBehaviour
    {
        [SerializeField] CombatTuningSO tuning;
        [Tooltip("Hiệu ứng chung (trúng đòn, vỡ giáp, trạng thái, phản ứng) + vật liệu sprite + chữ số pixel.")]
        [SerializeField] CombatVfxSO vfx;
        [Tooltip("Bộ chiêu theo thứ tự ElementType: Kim, Mộc, Thổ, Thủy, Hỏa. Thiếu thì dùng đòn cơ bản.")]
        [SerializeField] ElementMovesetSO[] movesets = new ElementMovesetSO[Elements.Count];
        [SerializeField] ElementType startElement = ElementType.Hoa;
        [Tooltip("Bản thử: mở cả 5 hệ. Khi có SaveSystem (P4-01) sẽ đọc từ save.")]
        [SerializeField] bool unlockAllElements = true;

        [Header("Input")]
        [SerializeField] InputActionReference attack;
        [SerializeField] InputActionReference skill;
        [SerializeField] InputActionReference ultimate;
        [SerializeField] InputActionReference elementPrevious;
        [SerializeField] InputActionReference elementNext;
        [SerializeField] InputActionReference elementWheel;
        [Tooltip("Phím 1–5: Mộc, Hỏa, Thổ, Kim, Thủy (thứ tự vòng Tương Sinh).")]
        [SerializeField] InputActionReference[] elementSlots = new InputActionReference[5];

        [Header("Hình giữ chỗ")]
        [Tooltip("Vệt chém tạm (quad) khi nhịp combo chưa có hiệu ứng.")]
        [SerializeField] Renderer slash;
        [Tooltip("Prefab giọt sương (BashTarget) cho phản ứng Ngưng Sương Hồi Năng.")]
        [SerializeField] BashTarget dewPrefab;

        const float SlashTime = 0.12f;
        const int DewPoolSize = 3;
        /// <summary>Hiệu ứng cận chiến vẽ quanh nhân vật mẫu 24×38 px của pixelfx; nâng lên cho khớp thân SON.</summary>
        static readonly Vector2 MeleeVfxLift = new Vector2(0f, 0.4f);

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        readonly CombatTarget[] _hits = new CombatTarget[16];
        readonly BashTarget[] _dews = new BashTarget[DewPoolSize];
        readonly float[] _dewExpire = new float[DewPoolSize];
        OriMovementController _controller;
        PlayerInputReader _reader;
        MaterialPropertyBlock _block;
        Action<Projectile, CombatTarget> _onProjectileHit;
        float _attackBuffer;
        float _slashTimer;
        float _comboResetTimer;

        public CombatTuningSO Tuning => tuning;
        public CombatVfxSO Vfx => vfx;
        public ElementalStance Stance { get; private set; }
        public SynergyTracker Synergy { get; private set; }
        public PlayerVitals Vitals { get; private set; }
        public float AttackCooldown { get; private set; }
        /// <summary>Nhịp combo kế tiếp (0..2).</summary>
        public int ComboIndex { get; private set; }
        public bool WheelOpen { get; private set; }
        public ElementType WheelPick { get; private set; }
        /// <summary>Tinh Luyện Bạc Sắc đang chờ đòn Kim kế tiếp.</summary>
        public bool TemperedEdgeReady { get; private set; }
        public Rect LastAttackArea { get; private set; }
        public int Facing => _controller != null && _controller.Motor != null ? _controller.Motor.Facing : 1;

        /// <summary>Vừa ra một nhịp combo: (nhịp 0..2, hệ).</summary>
        public event Action<int, ElementType> Attacked;
        /// <summary>Vừa dùng Kỹ năng (false) hoặc Tuyệt kỹ (true).</summary>
        public event Action<bool> Casted;
        /// <summary>Bậc vũ khí (lò rèn): nhân sát thương và tốc độ đánh.</summary>
        public float WeaponPower { get; set; } = 1f;
        public float AttackSpeed { get; set; } = 1f;

        /// <summary>Phản ứng Tương Sinh vừa kích (phản ứng, vị trí mục tiêu).</summary>
        public event Action<SynergyReaction, Vector3> ReactionTriggered;

        /// <summary>Cấu hình bằng code (test).</summary>
        public void Configure(CombatTuningSO combatTuning, ElementMovesetSO[] elementMovesets = null)
        {
            tuning = combatTuning;
            if (elementMovesets != null) movesets = elementMovesets;
            Initialize();
        }

        public ElementMovesetSO Moveset(ElementType e)
        {
            int i = (int)e - 1;
            return movesets != null && i >= 0 && i < movesets.Length ? movesets[i] : null;
        }

        void Awake()
        {
            _controller = GetComponent<OriMovementController>();
            _reader = GetComponent<PlayerInputReader>();
            _block = new MaterialPropertyBlock();
            _onProjectileHit = OnProjectileHit;
            if (vfx != null) CombatFx.Install(vfx);
            if (tuning != null) Initialize();
            if (slash != null) slash.enabled = false;
        }

        void Initialize()
        {
            Stance = new ElementalStance(startElement, unlockAllElements ? Elements.AllMask : Elements.Bit(startElement));
            Synergy = new SynergyTracker(tuning.synergyWindow);
            Vitals = new PlayerVitals(tuning.playerMaxHp, tuning.playerMaxSpirit, tuning.playerMaxBloom);
            ComboIndex = 0;
            ResetAbilities();
            ResetWeapon();
        }

        void OnEnable()
        {
            Enable(attack);
            Enable(skill);
            Enable(ultimate);
            Enable(elementPrevious);
            Enable(elementNext);
            Enable(elementWheel);
            if (elementSlots != null) foreach (var s in elementSlots) Enable(s);
        }

        void OnDisable() => Interrupt();

        /// <summary>Trúng đòn / ngã xuống: đóng bánh xe, cắt kỹ năng đang vận (Thác Cuốn Xoáy), xóa phím đánh gom sẵn.</summary>
        public void Interrupt()
        {
            if (WheelOpen) CloseWheel(false);
            EndChannels();
            _attackBuffer = 0f;
            CancelMove();
        }

        static void Enable(InputActionReference r) => r?.action?.Enable();
        static bool Pressed(InputActionReference r) => r != null && r.action != null && r.action.WasPressedThisFrame();

        void Update()
        {
            if (Stance == null) return;
            float dt = Time.deltaTime;
            Vitals.Tick(dt);
            if (AttackCooldown > 0f) AttackCooldown -= dt;
            if (_attackBuffer > 0f) _attackBuffer -= Time.unscaledDeltaTime;
            if (_comboResetTimer > 0f && (_comboResetTimer -= dt) <= 0f) ComboIndex = 0;
            UpdateDews();
            UpdateSlash(dt);
            UpdateAbilities(dt);
            if (Armed) UpdateWeapon(dt);

            if (PlayerControl.Blocked) { _attackBuffer = 0f; if (WheelOpen) CloseWheel(false); return; }
            if (Armed) { ReadWeaponInput(); return; }
            ReadElementInput();
            UpdateWheel();

            if (Pressed(attack)) _attackBuffer = tuning.attackBuffer;
            if (_attackBuffer > 0f && CanAttack)
            {
                _attackBuffer = 0f;
                Attack();
            }
            if (Pressed(skill) && CanCast && CastSkill()) Casted?.Invoke(false);
            // RT dùng chung với bám tường: sát tường thì nhường cho bám
            if (Pressed(ultimate) && CanCast && !UltimateButtonIsGrab() && CastUltimate()) Casted?.Invoke(true);
        }

        bool BashBusy => _controller.Bash != null && _controller.Bash.IsAiming;
        bool CanAttack => AttackCooldown <= 0f && !WheelOpen && !BashBusy && !Channeling;
        bool CanCast => Stance != null && !WheelOpen && !BashBusy && !Channeling;

        bool UltimateButtonIsGrab()
        {
            InputAction a = ultimate.action;
            bool gamepad = a.activeControl != null && a.activeControl.device is Gamepad;
            return gamepad && _controller.Motor != null && _controller.Motor.WallSide != 0;
        }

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
                // P3-02: nút này cũng là Móc Dây Leo khi có nụ hoa trong tầm
                VineGrapple grapple = _controller.Grapple;
                if (grapple != null && grapple.Enabled && (grapple.IsAttached || grapple.Candidate != null)) bashBusy = true;
                if (!bashBusy && !Channeling) OpenWheel();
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

        // ---------- Combo thường 3 nhịp (P2-07) ----------

        /// <summary>Đánh nhịp combo kế tiếp bằng hệ đang cầm. Trả về số mục tiêu trúng (nhịp bắn đạn: 0, trúng sau).</summary>
        public int Attack()
        {
            if (Stance == null) return 0;
            if (Armed) { if (BeatOpen) AttackWithWeapon(); return 0; }
            ElementType e = Stance.Current;
            int dir = Facing;
            ElementMovesetSO set = Moveset(e);

            int beat = ComboIndex;
            ComboStep step;
            if (set != null && set.combo != null && set.combo.Length > 0)
            {
                step = set.combo[ComboIndex % set.combo.Length];
                ComboIndex = (ComboIndex + 1) % set.combo.Length;
            }
            else
            {
                step = new ComboStep { damage = 1f, reach = tuning.basicReach, lockout = tuning.basicCooldown };
                ComboIndex = 0;
            }
            AttackCooldown = step.lockout / Mathf.Max(0.1f, AttackSpeed);
            Attacked?.Invoke(beat, e);
            _comboResetTimer = step.lockout + tuning.comboWindow;

            if (step.projectile)
            {
                Vector2 muzzle = (Vector2)transform.position + new Vector2(dir * BodySize.x * 0.5f, step.shot.muzzleHeight);
                if (step.vfx != null) PlayVfx(step.vfx, step.vfxOffset + MeleeVfxLift, dir);
                ProjectilePool.Fire(step.shot, muzzle, dir, e, tuning.basicDamage * step.damage, 1f, false, WorldMask, _onProjectileHit);
                LastAttackArea = new Rect(muzzle, Vector2.zero);
                return 0;
            }

            bool tempered = TemperedEdgeReady && e == ElementType.Kim;
            Vector2 reach = step.reach;
            if (tempered) reach.x *= tuning.temperedReachMultiplier;
            Rect area = FrontArea(reach, dir);
            LastAttackArea = area;
            if (step.vfx != null) PlayVfx(step.vfx, step.vfxOffset + MeleeVfxLift, dir);
            else ShowSlash(area, e);

            float critBonus = tempered ? tuning.temperedCritBonus : 0f;
            int n = Strike(area, e, step.damage, 1f, critBonus, step.knockback, dir, out _);
            if (n == 0) return 0;
            if (tempered) TemperedEdgeReady = false;
            if (step.embers > 0f)
                for (int i = 0; i < n; i++) _hits[i].ApplyBurn(tuning.emberDps, step.embers);
            Vitals.GainSpirit(tuning.spiritPerHit);
            RegisterSynergy(e, n);
            return n;
        }

        /// <summary>
        /// Đánh mọi mục tiêu trong <paramref name="area"/>: chí mạng, tia trúng đòn, đẩy lùi, tích Nộ Hoa. Kết quả nằm trong
        /// <see cref="_hits"/>[0..n). Không tự đăng ký Tương Sinh.
        /// </summary>
        int Strike(Rect area, ElementType e, float damageScale, float armorScale, float critBonus, float knockback, int dir, out int shatters)
        {
            shatters = 0;
            // P3-01: cổng nguyên tố trong vùng đánh (đúng hệ thì mở, sai hệ hiện "Cần hệ ...")
            SON.Traversal.ElementGate.Strike(area, e);
            SON.World.StrikeReceivers.Strike(area, e);
            SealCut(area, e);
            int n = CombatTarget.Overlap(area, _hits);
            for (int i = 0; i < n; i++)
            {
                int side = _hits[i].Center.x >= area.center.x ? 1 : -1;
                shatters += HitTarget(_hits[i], e, damageScale, armorScale, critBonus, knockback, dir != 0 ? dir : side) ? 1 : 0;
            }
            if (n == 0) return 0;
            if (shatters == 0) HitstopService.Light();
            Vitals.GainBloom(tuning.bloomPerHit + shatters * tuning.bloomPerShatter);
            return n;
        }

        /// <summary>Đang đánh bằng sóng đất (Địa Chấn, Trụ Hổ Phách): đi dưới vỏ Tinh Anh nên không bị chặn.</summary>
        bool _groundWave;

        /// <summary>
        /// Sóng chấn của Đập Đất Địa Chấn (P3-03): đánh hệ Thổ dưới vỏ chắn mọi mục tiêu trong <paramref name="area"/>
        /// và làm choáng <paramref name="stun"/> giây (choáng làm vỡ vỏ chắn mặt đất). Trả về số mục tiêu trúng.
        /// </summary>
        public int GroundShock(Rect area, float damageScale, float armorScale, float stun) =>
            ElementShock(area, ElementType.Tho, damageScale, armorScale, stun);

        /// <summary>
        /// Sóng nguyên tố quanh SON không theo hướng mặt (Đập Đất, Chân Hỏa bùng nắng): đánh mọi mục tiêu trong
        /// <paramref name="area"/> bằng hệ <paramref name="e"/>, đi dưới khiên một phía, làm choáng <paramref name="stun"/> giây.
        /// </summary>
        public int ElementShock(Rect area, ElementType e, float damageScale, float armorScale, float stun)
        {
            if (tuning == null) return 0;
            _groundWave = true;
            int n = Strike(area, e, damageScale, armorScale, 0f, 0f, 0, out _);
            _groundWave = false;
            if (stun > 0f) for (int i = 0; i < n; i++) _hits[i].ApplyStun(stun);
            return n;
        }

        /// <summary>Đánh một mục tiêu. Trả về true nếu vừa vỡ giáp.</summary>
        bool HitTarget(CombatTarget t, ElementType e, float damageScale, float armorScale, float critBonus, float knockback, int dir)
        {
            bool crit = UnityEngine.Random.value < tuning.baseCritChance + critBonus;
            float dmg = tuning.basicDamage * WeaponPower * GearDamage * BuffDamage * damageScale * (crit ? tuning.critMultiplier : 1f);
            // SON đứng bên nào của mục tiêu (khiên Tinh Anh chỉ chặn đòn từ phía trước nó)
            int side = _groundWave ? 0 : transform.position.x < t.Center.x ? -1 : 1;
            HitReport r = t.TakeHit(e, dmg, crit, armorScale, side);
            if (r.Blocked)
            {
                // khiên dội lại: SON bị đẩy lùi nhẹ, không mất máu
                if (!t.Invulnerable && _controller.Motor != null) _controller.Motor.ApplyKnockback(new Vector2(side * 6f, 2f), 0.12f);
                return false;
            }
            // spec §5.2 luật chống ức chế: giáp mà SON chưa có hệ khắc → nhấp nháy ổ khóa màu hệ cần dùng
            ElementType counter = Elements.CounteredBy(t.Element);
            if (t.Armor.HasArmor && counter != ElementType.None && !Stance.IsUnlocked(counter)) t.ShowLockHint(counter);
            Vector2 c = t.Center;
            CombatFx.Hit(e, new Vector2(c.x - dir * t.Size.x * 0.3f, c.y), dir, crit);
            if (knockback > 0f) t.Knockback(knockback, dir);
            return r.Shattered;
        }

        void RegisterSynergy(ElementType e, int hitCount)
        {
            SynergyReaction reaction = Synergy.RegisterHit(e, Time.time);
            if (reaction != SynergyReaction.None) ApplyReaction(reaction, hitCount);
        }

        void OnProjectileHit(Projectile p, CombatTarget t)
        {
            int dir = p.transform.position.x <= t.Center.x ? 1 : -1;
            bool shattered = HitTarget(t, p.Element, p.Damage / tuning.basicDamage, p.ArmorScale, 0f, 0f, dir);
            if (!shattered) HitstopService.Light();
            Vitals.GainBloom(tuning.bloomPerHit + (shattered ? tuning.bloomPerShatter : 0f));
            if (p.FromSkill) { if (Armed) OnWeaponShotHit(p, t); else OnSkillProjectileHit(p, t); }
            else Vitals.GainSpirit(tuning.spiritPerHit);
            _hits[0] = t;
            if (p.FromSkill && Armed) SealHit(p.Element, 1);
            RegisterSynergy(p.Element, 1);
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
                    CombatFx.Reaction(reaction, _hits[0].transform.position);
                    break;
                }
                case SynergyReaction.MagmaForge:
                    Vitals.AddShield(Vitals.MaxHp * tuning.magmaShieldPercent, tuning.magmaShieldDuration);
                    for (int i = 0; i < hitCount; i++) _hits[i].ApplySlow(tuning.magmaSlow, tuning.magmaSlowDuration);
                    Feed(FeedKind.Shield, Vitals.MaxHp * tuning.magmaShieldPercent);
                    ShowShield(tuning.magmaShieldDuration);
                    break;
                case SynergyReaction.TemperedEdge:
                    TemperedEdgeReady = true;
                    CombatFx.Reaction(reaction, (Vector2)transform.position + Vector2.up * 0.6f);
                    break;
                case SynergyReaction.Condense:
                    Vitals.GainSpirit(Vitals.MaxSpirit * tuning.condenseSpiritPercent);
                    SpawnDew(at + Vector3.up * 2.2f);
                    if (_seals[(int)ElementType.Thuy].special > 0f) SpawnDew(at + Vector3.up * 5.2f); // Ấn Thủy bậc 3: hai giọt nối nhau để Bash tiếp lên cao
                    Feed(FeedKind.Spirit, Vitals.MaxSpirit * tuning.condenseSpiritPercent);
                    CombatFx.Reaction(reaction, (Vector2)at + Vector2.up * 1.6f);
                    break;
                case SynergyReaction.BloomMend:
                    Vitals.Heal(Vitals.MaxHp * tuning.bloomHealPercent);
                    for (int i = 0; i < hitCount; i++) _hits[i].ApplyRoot(tuning.bloomRoot);
                    Feed(FeedKind.Heal, Vitals.MaxHp * tuning.bloomHealPercent);
                    CombatFx.Reaction(reaction, transform.position);
                    break;
            }

            Vitals.GainBloom(tuning.bloomPerReaction);
            CombatFeed.Push(new FeedEntry { Position = at + Vector3.up * 2.5f, Kind = FeedKind.Reaction, Reaction = reaction, Time = Time.time });
            ReactionTriggered?.Invoke(reaction, at);
        }

        void Feed(FeedKind kind, float value, string label = null) =>
            CombatFeed.Push(new FeedEntry { Position = transform.position + Vector3.up * 3.6f, Kind = kind, Value = value, Label = label, Time = Time.time });

        // ---------- Vùng đánh, hiệu ứng ----------

        Vector2 BodySize => _controller != null && _controller.Tuning != null ? _controller.Tuning.colliderSize : new Vector2(1f, 3f);
        int WorldMask => _controller != null ? _controller.CollisionMask.value : 0;

        /// <summary>Hình chữ nhật trước mặt, bắt đầu hơi lấn vào thân, canh giữa theo chiều cao thân.</summary>
        Rect FrontArea(Vector2 reach, int dir)
        {
            Vector2 body = BodySize;
            Vector2 feet = transform.position;
            float x0 = dir > 0 ? feet.x + body.x * 0.5f - 0.3f : feet.x - body.x * 0.5f + 0.3f - reach.x;
            return new Rect(x0, feet.y + body.y * 0.5f - reach.y * 0.5f, reach.x, reach.y);
        }

        /// <summary>Phát hiệu ứng với gốc ở chân SON, lệch <paramref name="offset"/> (x theo hướng mặt).</summary>
        VfxHandle PlayVfx(VfxClipSO clip, Vector2 offset, int dir, float loopDuration = 0f, bool follow = false)
        {
            Vector2 at = (Vector2)transform.position + new Vector2(offset.x * dir, offset.y);
            return VfxPool.Play(clip, at, dir < 0, loopDuration, follow ? transform : null);
        }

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
