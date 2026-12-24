using System;
using System.Collections.Generic;
using SON.Combat;
using SON.Core;
using SON.Progression;
using SON.VFX;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SON.Enemies
{
    public enum EnemyState
    {
        Patrol,
        Chase,
        /// <summary>Báo trước đòn (spec §5.5: 0.4–0.6 s): dấu ! trên đầu, thân sáng đỏ. Chỉ Choáng mới cắt được.</summary>
        Telegraph,
        Attack,
        /// <summary>Hồi sau đòn: đứng yên, cửa sổ phản công.</summary>
        Recover,
        /// <summary>Khựng ngắn khi trúng đòn lúc đang đi / đuổi.</summary>
        Flinch,
        /// <summary>Choáng (Kích Hệ Phá Giáp, Địa Chấn Hổ Phách): không làm gì, không gây sát thương chạm.</summary>
        Stunned,
        /// <summary>Mất dấu SON: về chỗ đứng gốc.</summary>
        Return,
        /// <summary>Quái Đột Biến đổi hệ (spec §5.5: 1.0 s, thân chuyển màu): đứng yên.</summary>
        Shift,
        /// <summary>Đứng yên theo lệnh (Boss chuyển phase).</summary>
        Hold,
        Dead,
        /// <summary>Đi lại tự do: vừa phát hiện SON, sững lại một nhịp rồi đuổi.</summary>
        Alerted,
        /// <summary>Đi lại tự do: mất dấu, tới chỗ thấy cuối và ngó quanh.</summary>
        Search,
    }

    /// <summary>
    /// P2-10: khung AI quái thường. Máy trạng thái Đi tuần → Đuổi → Báo trước → Ra đòn → Hồi, cộng Khựng / Choáng / Về chỗ.
    /// Máu, giáp, trạng thái (choáng, trói, chậm, cháy) nằm ở <see cref="CombatTarget"/>; ở đây lo di chuyển trên đất
    /// (không tự bước khỏi mép vực, đẩy lùi thì có thể rơi), chọn đòn, vùng đánh và sát thương chạm thân.
    /// Bị hạ thì rơi tài nguyên cố định; SON hồi sinh thì mọi quái về chỗ cũ (<see cref="ResetAll"/>).
    /// </summary>
    [RequireComponent(typeof(CombatTarget))]
    [NoAutoStaticsCleanup] // danh sách tự dọn qua OnEnable/OnDisable
    public partial class EnemyController : MonoBehaviour
    {
        static readonly List<EnemyController> s_all = new List<EnemyController>(32);

        [SerializeField] EnemyDefinitionSO definition;
        [Tooltip("Layer địa hình (đất, tường) để đi và va chạm.")]
        [SerializeField] LayerMask worldMask = 1 << 7;
        [Tooltip("Phần hình ảnh, lật theo hướng mặt.")]
        [SerializeField] Transform visual;
        [SerializeField] int startFacing = -1;

        const float Gravity = 40f;
        const float MaxFall = 30f;
        const float Skin = 0.02f;
        const float FaceDeadZone = 0.3f;
        const float ContactKnockback = 0.7f;

        CombatTarget _target;
        Vector3 _home;
        float _vy;
        float _cooldown;
        int _patrolDir;
        int _nextAttack;
        bool _attackLanded;
        VfxHandle _alert;
        float _shiftTimer;
        float _holdTime;
        float _slamFromX, _slamToX;
        Vector3 _visualBase;
        Vector2 _dive;
        float _bob;

        /// <summary>Boss: phase hiện tại (đòn có minPhase lớn hơn thì chưa dùng).</summary>
        public int Phase { get; set; } = 1;
        /// <summary>Boss cuồng nộ: nhân tốc độ đi, thời gian báo trước, nghỉ giữa đòn.</summary>
        public float SpeedScale { get; set; } = 1f;
        public float TelegraphScale { get; set; } = 1f;
        public float CooldownScale { get; set; } = 1f;
        /// <summary>Hệ sẽ đổi sang (quái Đột Biến), và tiến độ đổi 0..1 khi đang <see cref="EnemyState.Shift"/>.</summary>
        public ElementType NextElement { get; private set; }
        public float ShiftProgress => State == EnemyState.Shift && definition != null ? Mathf.Clamp01(StateTime / definition.shiftTime) : 0f;
        public float ShiftTimer => _shiftTimer;
        public float TelegraphTime => CurrentAttack.telegraph * TelegraphScale;

        /// <summary>Đòn Đập vừa chạm đất (Boss mở cửa sổ phản công).</summary>
        public event Action<EnemyController> SlamLanded;
        /// <summary>Về chỗ cũ (SON hồi sinh).</summary>
        public event Action<EnemyController> WasReset;

        public static IReadOnlyList<EnemyController> All => s_all;

        public EnemyDefinitionSO Definition => definition;
        public CombatTarget Target => _target;
        public EnemyState State { get; private set; }
        public float StateTime { get; private set; }
        public int Facing { get; private set; }
        public bool Grounded { get; private set; }
        /// <summary>Đòn đang báo trước / đang ra (−1 nếu không).</summary>
        public int AttackIndex { get; private set; } = -1;
        public EnemyAttackSpec CurrentAttack => AttackIndex >= 0 ? definition.attacks[AttackIndex] : default;
        public Rect LastAttackBox { get; private set; }

        /// <summary>Đặt mọi quái trong scene về chỗ cũ, đầy máu (SON hồi sinh ở Đài Hoa Nhụy).</summary>
        public static void ResetAll()
        {
            for (int i = 0; i < s_all.Count; i++) s_all[i].ResetToHome();
        }

        /// <summary>Cấu hình bằng code (công cụ dựng scene, test).</summary>
        public void Configure(EnemyDefinitionSO def, CombatTuningSO tuning, LayerMask world)
        {
            definition = def;
            worldMask = world;
            if (_target == null) _target = GetComponent<CombatTarget>();
            _target.Configure(tuning, def.element, def.maxArmor, def.maxHp);
            _target.SetSize(def.size);
            Setup();
        }

        void Awake()
        {
            _target = GetComponent<CombatTarget>();
            Setup();
            _target.Hit += OnHit;
        }

        void Setup()
        {
            _target.DriveKnockback = false;
            _target.TrainingDummy = false;
            _home = transform.position;
            Facing = startFacing >= 0 ? 1 : -1;
            _patrolDir = Facing;
            if (visual != null) _visualBase = visual.localPosition;
            ResetShift();
            Enter(EnemyState.Patrol);
        }

        void ResetShift()
        {
            if (definition == null) return;
            _shiftTimer = definition.shiftInterval;
            NextElement = definition.IsMutant ? definition.secondElement : definition.element;
        }

        /// <summary>Đứng yên <paramref name="seconds"/> giây (Boss chuyển phase), hủy đòn đang báo / đang ra.</summary>
        public void Hold(float seconds)
        {
            _holdTime = seconds;
            AttackIndex = -1;
            Enter(EnemyState.Hold);
        }

        void OnEnable() => s_all.Add(this);
        void OnDisable() => s_all.Remove(this);
        void OnDestroy() { if (_target != null) _target.Hit -= OnHit; }

        /// <summary>Đặt chỗ gốc mới (quái ra theo đợt).</summary>
        public void SetHome(Vector3 p) { _home = p; }

        public void ResetToHome()
        {
            _alert.Stop(true);
            if (_target.Armor != null) _target.Revive();
            _target.SetHome(_home);
            _dive = Vector2.zero;
            _vy = 0f;
            _cooldown = 0f;
            _nextAttack = 0;
            Facing = startFacing >= 0 ? 1 : -1;
            _patrolDir = Facing;
            ResetRoam();
            Phase = 1;
            SpeedScale = TelegraphScale = CooldownScale = 1f;
            if (definition != null) _target.SetElement(definition.element);
            ResetShift();
            Enter(EnemyState.Patrol);
            ApplyFacing();
            WasReset?.Invoke(this);
        }

        void Update()
        {
            if (definition == null || _target.Armor == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (!_target.IsAlive)
            {
                if (State != EnemyState.Dead) Die();
                return;
            }

            float pace = _target.SlowRemaining > 0f ? 1f - _target.SlowAmount : 1f;
            float aiDt = dt * pace;
            StateTime += aiDt;
            if (_cooldown > 0f) _cooldown -= aiDt;

            PlayerHealth player = PlayerHealth.Current;
            bool hasPlayer = player != null && !player.IsDead;

            if (_target.IsStunned)
            {
                if (State != EnemyState.Stunned) Enter(EnemyState.Stunned);
            }
            else if (State == EnemyState.Stunned) Enter(EnemyState.Chase);

            // quái Đột Biến: hết giờ thì đổi hệ, nhưng không cắt ngang đòn đang ra
            if (definition.IsMutant && State != EnemyState.Stunned && State != EnemyState.Shift)
            {
                _shiftTimer -= aiDt;
                if (_shiftTimer <= 0f && (State == EnemyState.Patrol || State == EnemyState.Chase || State == EnemyState.Return))
                    Enter(EnemyState.Shift);
            }

            float moveX = Think(player, hasPlayer);
            if (_target.RootRemaining > 0f) moveX = 0f;

            if (hasPlayer && State != EnemyState.Stunned && State != EnemyState.Hold && definition.contactDamage > 0f && _target.Bounds.Overlaps(player.Hurtbox))
                player.TakeHit(definition.contactDamage, _target.Element, _target.Center, ContactKnockback);

            Move(moveX * pace, _target.KnockVelocity, dt);
            ApplyFacing();
        }

        /// <summary>Một bước của máy trạng thái. Trả về vận tốc tự đi (u/s).</summary>
        float Think(PlayerHealth player, bool hasPlayer)
        {
            EnemyDefinitionSO d = definition;
            switch (State)
            {
                case EnemyState.Patrol:
                    if (d.roams) return RoamStep(player, hasPlayer);
                    if (hasPlayer && Sees(player)) { Enter(EnemyState.Chase); return 0f; }
                    if (d.patrolRadius <= 0f) return 0f;
                    float px = transform.position.x;
                    if ((px > _home.x + d.patrolRadius && _patrolDir > 0) || (px < _home.x - d.patrolRadius && _patrolDir < 0)) _patrolDir = -_patrolDir;
                    Facing = _patrolDir;
                    return _patrolDir * d.patrolSpeed;

                case EnemyState.Return:
                    if (hasPlayer && Sees(player) && InLeash(player)) { Enter(EnemyState.Chase); return 0f; }
                    float toHome = _home.x - transform.position.x;
                    if (Mathf.Abs(toHome) < 0.2f) { Enter(EnemyState.Patrol); return 0f; }
                    Facing = toHome > 0f ? 1 : -1;
                    return Facing * d.moveSpeed * SpeedScale;

                case EnemyState.Chase:
                {
                    if (d.roams) { if (!KeepsTrack(player, hasPlayer)) return 0f; }
                    else if (!hasPlayer || !InLeash(player)) { Enter(EnemyState.Return); return 0f; }
                    float dx = player.Center.x - _target.Center.x;
                    if (Mathf.Abs(dx) > FaceDeadZone) Facing = dx > 0f ? 1 : -1;
                    float gap = Mathf.Max(0f, Mathf.Abs(dx) - (_target.Size.x + player.Hurtbox.width) * 0.5f);
                    bool sameLevel = Mathf.Abs(player.Hurtbox.y - transform.position.y) <= d.aggroHeight;
                    if (_cooldown <= 0f && sameLevel && !_leaping && PickAttack(gap, out int index))
                    {
                        AttackIndex = index;
                        Enter(EnemyState.Telegraph);
                        return 0f;
                    }
                    // quái bay / bắn xa giữ khoảng cách
                    if (d.roams && !d.flying) return ChaseStep(player, gap);
                    if (d.flying) return gap > 3.5f ? Facing * d.moveSpeed * SpeedScale : gap < 1.5f ? -Facing * d.moveSpeed * 0.7f : 0f;
                    return gap > 0.25f ? Facing * d.moveSpeed * SpeedScale : 0f;
                }

                case EnemyState.Alerted: return AlertStep(player, hasPlayer);
                case EnemyState.Search: return SearchStep(player, hasPlayer);

                case EnemyState.Telegraph:
                    if (StateTime >= TelegraphTime) Enter(EnemyState.Attack, player);
                    return 0f;

                case EnemyState.Attack:
                {
                    EnemyAttackSpec a = CurrentAttack;
                    if (a.kind == EnemyAttackKind.Slam) return SlamStep(a, player, hasPlayer);
                    if (a.kind == EnemyAttackKind.Shoot)
                    {
                        if (StateTime >= a.active) Enter(EnemyState.Recover);
                        return 0f;
                    }
                    Rect box = AttackBox(a);
                    LastAttackBox = box;
                    if (!_attackLanded && hasPlayer && box.Overlaps(player.Hurtbox))
                        _attackLanded = player.TakeHit(a.damage, _target.Element, _target.Center, a.knockback);
                    if (StateTime >= a.active) { Enter(EnemyState.Recover); return 0f; }
                    if (d.flying) return 0f; // bổ nhào: MoveFlying lo
                    return a.kind == EnemyAttackKind.Lunge && a.active > 0f ? Facing * a.lungeDistance / a.active : 0f;
                }

                case EnemyState.Recover:
                    if (StateTime >= CurrentAttack.recovery)
                    {
                        _cooldown = d.attackCooldown * CooldownScale;
                        AttackIndex = -1;
                        Enter(EnemyState.Chase);
                    }
                    return 0f;

                case EnemyState.Flinch:
                    if (StateTime >= d.flinchTime) Enter(EnemyState.Chase);
                    return 0f;

                case EnemyState.Shift:
                    if (StateTime >= d.shiftTime) FinishShift();
                    return 0f;

                case EnemyState.Hold:
                    if (StateTime >= _holdTime) Enter(EnemyState.Chase);
                    return 0f;

                default:
                    return 0f;
            }
        }

        /// <summary>Đập: bay vòng cung tới chỗ SON đứng lúc ra đòn, chạm đất thì đánh hai bên thân.</summary>
        float SlamStep(in EnemyAttackSpec a, PlayerHealth player, bool hasPlayer)
        {
            float k = a.active > 0f ? Mathf.Clamp01(StateTime / a.active) : 1f;
            if (visual != null) visual.localPosition = _visualBase + Vector3.up * (Mathf.Sin(k * Mathf.PI) * a.leapHeight);
            if (k < 1f) return a.active > 0f ? (_slamToX - _slamFromX) / a.active : 0f;

            if (visual != null) visual.localPosition = _visualBase;
            Vector2 feet = transform.position;
            Rect box = new Rect(feet.x - a.reach.x * 0.5f, feet.y - 0.2f, a.reach.x, a.reach.y);
            LastAttackBox = box;
            if (hasPlayer && box.Overlaps(player.Hurtbox)) player.TakeHit(a.damage, _target.Element, _target.Center, a.knockback);
            if (a.vfx != null) VfxPool.Play(a.vfx, transform.position + new Vector3(0f, a.vfxOffset.y, 0f), Facing < 0);
            HitstopService.Light();
            Enter(EnemyState.Recover);
            SlamLanded?.Invoke(this);
            return 0f;
        }

        void FinishShift()
        {
            ElementType next = NextElement;
            NextElement = _target.Element;
            _target.SetElement(next);
            _shiftTimer = definition.shiftInterval;
            CombatFeed.Push(new FeedEntry { Position = _target.Center + Vector2.up * 0.6f, Kind = FeedKind.Notice, Label = ShiftLabel(next), Element = next, Time = Time.time });
            Enter(EnemyState.Chase);
        }

        static string[] s_shiftLabels;

        /// <summary>Chữ "Đổi hệ: X" dựng sẵn một lần (không cấp phát trong lúc chơi).</summary>
        static string ShiftLabel(ElementType e)
        {
            if (s_shiftLabels == null)
            {
                var values = (ElementType[])Enum.GetValues(typeof(ElementType));
                int max = 0;
                for (int i = 0; i < values.Length; i++) max = Mathf.Max(max, (int)values[i]);
                s_shiftLabels = new string[max + 1];
                for (int i = 0; i < values.Length; i++) s_shiftLabels[(int)values[i]] = "Đổi hệ: " + Elements.DisplayName(values[i]);
            }
            int k = (int)e;
            return k >= 0 && k < s_shiftLabels.Length ? s_shiftLabels[k] : "Đổi hệ";
        }

        /// <summary>Xoay vòng các đòn, lấy đòn đầu tiên với tới SON.</summary>
        bool PickAttack(float gap, out int index)
        {
            EnemyAttackSpec[] list = definition.attacks;
            index = -1;
            if (list == null || list.Length == 0) return false;
            for (int k = 0; k < list.Length; k++)
            {
                int i = (_nextAttack + k) % list.Length;
                if (gap > list[i].triggerRange || list[i].minPhase > Phase) continue;
                index = i;
                _nextAttack = (i + 1) % list.Length;
                return true;
            }
            return false;
        }

        bool Sees(PlayerHealth p)
        {
            Vector2 d = p.Center - _target.Center;
            return Mathf.Abs(d.x) <= definition.aggroRange && Mathf.Abs(d.y) <= definition.aggroHeight;
        }

        bool InLeash(PlayerHealth p) => Mathf.Abs(p.Center.x - _home.x) <= definition.leashRange;

        Rect AttackBox(in EnemyAttackSpec a)
        {
            Vector2 feet = transform.position;
            if (definition.flying) return new Rect(feet.x - a.reach.x * 0.5f, feet.y + _target.Size.y * 0.5f - a.reach.y * 0.5f, a.reach.x, a.reach.y);
            float half = _target.Size.x * 0.5f;
            float x0 = Facing > 0 ? feet.x + half - 0.2f : feet.x - half + 0.2f - a.reach.x;
            return new Rect(x0, feet.y + _target.Size.y * 0.5f - a.reach.y * 0.5f, a.reach.x, a.reach.y);
        }

        void Enter(EnemyState s, PlayerHealth player = null)
        {
            if (State == EnemyState.Telegraph && s != EnemyState.Attack) _alert.Stop(true);
            if (State == EnemyState.Attack && s != EnemyState.Recover && visual != null) visual.localPosition = _visualBase;
            if (State == EnemyState.Shift && s != EnemyState.Chase) _shiftTimer = Mathf.Min(_shiftTimer, 2f); // bị cắt (choáng) thì thử lại sớm
            State = s;
            StateTime = 0f;
            switch (s)
            {
                case EnemyState.Telegraph:
                    if (definition != null && definition.alert != null)
                        _alert = VfxPool.Play(definition.alert, transform.position + Vector3.up * (_target.Size.y + 0.1f), false, 0f, transform);
                    break;
                case EnemyState.Attack:
                {
                    _attackLanded = false;
                    EnemyAttackSpec a = CurrentAttack;
                    if (a.kind == EnemyAttackKind.Slam)
                    {
                        _slamFromX = transform.position.x;
                        float aim = player != null ? player.Center.x : _slamFromX + Facing * a.lungeDistance;
                        _slamToX = _slamFromX + Mathf.Clamp(aim - _slamFromX, -a.lungeDistance, a.lungeDistance);
                        break; // hiệu ứng phát lúc chạm đất
                    }
                    if (definition.flying)
                    {
                        Vector2 to = player != null ? player.Center - _target.Center : new Vector2(Facing, -1f);
                        _dive = (to.sqrMagnitude > 0.01f ? to.normalized : Vector2.down) * (a.active > 0f ? a.lungeDistance / a.active : 0f);
                    }
                    if (a.kind == EnemyAttackKind.Shoot) Shoot(a, player);
                    if (a.vfx != null)
                        VfxPool.Play(a.vfx, transform.position + new Vector3(a.vfxOffset.x * Facing, a.vfxOffset.y, 0f), Facing < 0, 0f,
                            a.kind == EnemyAttackKind.Lunge ? transform : null);
                    break;
                }
                case EnemyState.Shift:
                    if (definition != null && definition.shiftVfx != null)
                        VfxPool.Play(definition.shiftVfx, transform.position + Vector3.up * (_target.Size.y * 0.5f), false, 0f, transform,
                            Elements.Color(NextElement), 0);
                    AttackIndex = -1;
                    break;
                case EnemyState.Stunned:
                case EnemyState.Flinch:
                case EnemyState.Patrol:
                case EnemyState.Return:
                case EnemyState.Hold:
                    AttackIndex = -1;
                    break;
            }
        }

        void Shoot(in EnemyAttackSpec a, PlayerHealth player)
        {
            Vector2 from = (Vector2)transform.position + new Vector2(a.muzzle.x * Facing, a.muzzle.y);
            Vector2 dir = player != null ? player.Center - from : new Vector2(Facing, 0f);
            if (dir.x * Facing < 0.3f) dir = new Vector2(Facing, Mathf.Clamp(dir.y, -1f, 1f));
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            int n = Mathf.Max(1, a.shots);
            for (int i = 0; i < n; i++)
                EnemyProjectile.Fire(from, angle + (i - (n - 1) * 0.5f) * a.shotSpread, a.shotSpeed, a.damage, _target.Element, a.knockback, a.shotVfx, a.shotImpact, worldMask);
        }

        void OnHit(CombatTarget t, HitReport r)
        {
            if (State == EnemyState.Dead || r.Blocked) return;
            PlayerHealth p = PlayerHealth.Current;
            if (p != null) Facing = p.Center.x >= _target.Center.x ? 1 : -1;
            // đang báo trước / ra đòn thì không khựng (chỉ Choáng cắt đòn); còn lại khựng ngắn rồi đuổi
            if (State == EnemyState.Patrol || State == EnemyState.Chase || State == EnemyState.Return || State == EnemyState.Recover
                || State == EnemyState.Alerted || State == EnemyState.Search)
            {
                if (p != null) Remember(p); // bị đánh thì biết ngay SON ở đâu
                if (definition != null && definition.flinchTime > 0f) Enter(EnemyState.Flinch);
                else Enter(EnemyState.Chase);
            }
        }

        void Die()
        {
            _alert.Stop(true);
            Enter(EnemyState.Dead);
            AttackIndex = -1;
            Vector2 c = _target.Center;
            if (definition.death != null) VfxPool.Play(definition.death, new Vector3(c.x, transform.position.y, 0f));
            if (definition.drops != null)
                for (int i = 0; i < definition.drops.Length; i++)
                    if (definition.drops[i].Drops(UnityEngine.Random.value)) ResourcePickup.Spawn(definition.drops[i].resource, c, definition.drops[i].count, worldMask);
        }

        // ---------- Di chuyển trên đất ----------

        /// <summary>Quái bay: lượn tới độ cao trên đầu SON, bổ nhào lúc ra đòn, choáng thì rơi xuống đất.</summary>
        void MoveFlying(float selfVx, float knockVx, float dt)
        {
            Vector3 p = transform.position;
            Vector2 v = new Vector2(selfVx + knockVx, 0f);
            PlayerHealth player = PlayerHealth.Current;
            _bob += dt;
            if (State == EnemyState.Stunned) { _vy = Mathf.Max(_vy - Gravity * dt, -MaxFall); v = new Vector2(knockVx, _vy); }
            else
            {
                _vy = 0f;
                if (State == EnemyState.Attack) v += _dive;
                else
                {
                    float goal = definition.roams ? RoamHeight() : _home.y;
                    if ((State == EnemyState.Chase || State == EnemyState.Recover || State == EnemyState.Flinch) && player != null)
                        goal = player.transform.position.y + definition.hoverHeight;
                    goal += Mathf.Sin(_bob * 2.4f) * 0.35f;
                    if (State != EnemyState.Telegraph) v.y = Mathf.Clamp((goal - p.y) * 3f, -definition.moveSpeed * 1.4f, definition.moveSpeed * 1.4f);
                }
            }
            Vector2 half = _target.Size * 0.5f;
            Vector3 c = p + Vector3.up * half.y;
            float dx = v.x * dt, dy = v.y * dt;
            if (dx != 0f && Physics.Raycast(c, new Vector3(Mathf.Sign(dx), 0f, 0f), out RaycastHit hx, half.x + Mathf.Abs(dx) + Skin, worldMask, QueryTriggerInteraction.Ignore))
            {
                dx = Mathf.Sign(dx) * Mathf.Max(0f, hx.distance - half.x - Skin);
                if (definition.roams) RoamTurn();
                else if (State == EnemyState.Patrol) _patrolDir = -_patrolDir;
            }
            if (dy != 0f && Physics.Raycast(c + new Vector3(dx, 0f, 0f), new Vector3(0f, Mathf.Sign(dy), 0f), out RaycastHit hy, half.y + Mathf.Abs(dy) + Skin, worldMask, QueryTriggerInteraction.Ignore))
            {
                dy = Mathf.Sign(dy) * Mathf.Max(0f, hy.distance - half.y - Skin);
                _vy = 0f;
            }
            transform.position = new Vector3(p.x + dx, p.y + dy, p.z);
            Grounded = false;
        }

        void Move(float selfVx, float knockVx, float dt)
        {
            if (definition.flying) { MoveFlying(selfVx, knockVx, dt); return; }
            int groundMask = worldMask | SON.Player.WorldLayers.OneWayMask; // đứng được cả trên bệ mỏng
            Vector3 p = transform.position;
            float half = _target.Size.x * 0.5f;
            float midY = p.y + _target.Size.y * 0.5f;

            if (definition.roams) selfVx = Climb(selfVx, p, half, groundMask, dt);

            // tự đi: không bước khỏi mép vực
            if (selfVx != 0f && Grounded && !_leaping)
            {
                float dir = Mathf.Sign(selfVx);
                Vector3 probe = new Vector3(p.x + dir * (half + 0.1f) + selfVx * dt, p.y + 0.5f, 0f);
                if (!Physics.Raycast(probe, Vector3.down, 1.2f, groundMask, QueryTriggerInteraction.Ignore))
                {
                    selfVx = 0f;
                    if (State == EnemyState.Patrol) _patrolDir = -_patrolDir;
                }
            }

            float dx = (selfVx + knockVx) * dt;
            if (dx != 0f)
            {
                float dir = Mathf.Sign(dx);
                if (Physics.Raycast(new Vector3(p.x, midY, 0f), new Vector3(dir, 0f, 0f), out RaycastHit wall,
                        half + Mathf.Abs(dx) + Skin, worldMask, QueryTriggerInteraction.Ignore))
                {
                    dx = dir * Mathf.Max(0f, wall.distance - half - Skin);
                    if (definition.roams) { if (Grounded) RoamTurn(); }
                    else if (State == EnemyState.Patrol) _patrolDir = -_patrolDir;
                }
                p.x += dx;
            }

            // trọng lực, bám đất
            float fall = Mathf.Max(0f, -_vy * dt);
            if (_vy <= 0f && Physics.Raycast(new Vector3(p.x, p.y + 0.5f, 0f), Vector3.down, out RaycastHit ground,
                    0.5f + fall + 0.05f, groundMask, QueryTriggerInteraction.Ignore))
            {
                p.y = ground.point.y;
                _vy = 0f;
                Grounded = true;
                _leaping = false;
            }
            else
            {
                Grounded = false;
                _vy = Mathf.Max(_vy - Gravity * dt, -MaxFall);
                p.y += _vy * dt;
            }
            transform.position = p;

            // rơi khỏi map
            if (p.y < (definition.roams ? _lastGroundY : _home.y) - 40f) _target.TakeTrueDamage(_target.Armor.MaxHp, FeedKind.Damage);
        }

        void ApplyFacing()
        {
            if (visual == null) return;
            Vector3 s = visual.localScale;
            s.x = Mathf.Abs(s.x) * Facing;
            visual.localScale = s;
        }

        void OnDrawGizmosSelected()
        {
            if (definition == null) return;
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.8f);
            Rect a = LastAttackBox;
            Gizmos.DrawWireCube(new Vector3(a.center.x, a.center.y, 0f), new Vector3(a.width, a.height, 0.2f));
            Gizmos.color = new Color(1f, 0.8f, 0.3f, 0.4f);
            Vector3 h = Application.isPlaying ? _home : transform.position;
            Gizmos.DrawWireCube(h + Vector3.up * 1.5f, new Vector3(definition.aggroRange * 2f, definition.aggroHeight * 2f, 0.1f));
        }
    }
}
