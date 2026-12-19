using System.Collections.Generic;
using SON.Combat;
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
        Dead,
    }

    /// <summary>
    /// P2-10: khung AI quái thường. Máy trạng thái Đi tuần → Đuổi → Báo trước → Ra đòn → Hồi, cộng Khựng / Choáng / Về chỗ.
    /// Máu, giáp, trạng thái (choáng, trói, chậm, cháy) nằm ở <see cref="CombatTarget"/>; ở đây lo di chuyển trên đất
    /// (không tự bước khỏi mép vực, đẩy lùi thì có thể rơi), chọn đòn, vùng đánh và sát thương chạm thân.
    /// Bị hạ thì rơi tài nguyên cố định; SON hồi sinh thì mọi quái về chỗ cũ (<see cref="ResetAll"/>).
    /// </summary>
    [RequireComponent(typeof(CombatTarget))]
    [NoAutoStaticsCleanup] // danh sách tự dọn qua OnEnable/OnDisable
    public class EnemyController : MonoBehaviour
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
            Enter(EnemyState.Patrol);
        }

        void OnEnable() => s_all.Add(this);
        void OnDisable() => s_all.Remove(this);
        void OnDestroy() { if (_target != null) _target.Hit -= OnHit; }

        public void ResetToHome()
        {
            _alert.Stop(true);
            if (_target.Armor != null) _target.Revive();
            _target.SetHome(_home);
            _vy = 0f;
            _cooldown = 0f;
            _nextAttack = 0;
            Facing = startFacing >= 0 ? 1 : -1;
            _patrolDir = Facing;
            Enter(EnemyState.Patrol);
            ApplyFacing();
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

            float moveX = Think(player, hasPlayer);
            if (_target.RootRemaining > 0f) moveX = 0f;

            if (hasPlayer && State != EnemyState.Stunned && definition.contactDamage > 0f && _target.Bounds.Overlaps(player.Hurtbox))
                player.TakeHit(definition.contactDamage, definition.element, _target.Center, ContactKnockback);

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
                    return Facing * d.moveSpeed;

                case EnemyState.Chase:
                {
                    if (!hasPlayer || !InLeash(player)) { Enter(EnemyState.Return); return 0f; }
                    float dx = player.Center.x - _target.Center.x;
                    if (Mathf.Abs(dx) > FaceDeadZone) Facing = dx > 0f ? 1 : -1;
                    float gap = Mathf.Max(0f, Mathf.Abs(dx) - (_target.Size.x + player.Hurtbox.width) * 0.5f);
                    bool sameLevel = Mathf.Abs(player.Hurtbox.y - transform.position.y) <= d.aggroHeight;
                    if (_cooldown <= 0f && sameLevel && PickAttack(gap, out int index))
                    {
                        AttackIndex = index;
                        Enter(EnemyState.Telegraph);
                        return 0f;
                    }
                    return gap > 0.25f ? Facing * d.moveSpeed : 0f;
                }

                case EnemyState.Telegraph:
                    if (StateTime >= CurrentAttack.telegraph) Enter(EnemyState.Attack);
                    return 0f;

                case EnemyState.Attack:
                {
                    EnemyAttackSpec a = CurrentAttack;
                    Rect box = AttackBox(a);
                    LastAttackBox = box;
                    if (!_attackLanded && hasPlayer && box.Overlaps(player.Hurtbox))
                        _attackLanded = player.TakeHit(a.damage, d.element, _target.Center, a.knockback);
                    if (StateTime >= a.active) { Enter(EnemyState.Recover); return 0f; }
                    return a.kind == EnemyAttackKind.Lunge && a.active > 0f ? Facing * a.lungeDistance / a.active : 0f;
                }

                case EnemyState.Recover:
                    if (StateTime >= CurrentAttack.recovery)
                    {
                        _cooldown = d.attackCooldown;
                        AttackIndex = -1;
                        Enter(EnemyState.Chase);
                    }
                    return 0f;

                case EnemyState.Flinch:
                    if (StateTime >= d.flinchTime) Enter(EnemyState.Chase);
                    return 0f;

                default:
                    return 0f;
            }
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
                if (gap > list[i].triggerRange) continue;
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
            float half = _target.Size.x * 0.5f;
            float x0 = Facing > 0 ? feet.x + half - 0.2f : feet.x - half + 0.2f - a.reach.x;
            return new Rect(x0, feet.y + _target.Size.y * 0.5f - a.reach.y * 0.5f, a.reach.x, a.reach.y);
        }

        void Enter(EnemyState s)
        {
            if (State == EnemyState.Telegraph && s != EnemyState.Attack) _alert.Stop(true);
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
                    if (a.vfx != null)
                        VfxPool.Play(a.vfx, transform.position + new Vector3(a.vfxOffset.x * Facing, a.vfxOffset.y, 0f), Facing < 0, 0f,
                            a.kind == EnemyAttackKind.Lunge ? transform : null);
                    break;
                }
                case EnemyState.Stunned:
                case EnemyState.Flinch:
                case EnemyState.Patrol:
                case EnemyState.Return:
                    AttackIndex = -1;
                    break;
            }
        }

        void OnHit(CombatTarget t, HitReport r)
        {
            if (State == EnemyState.Dead) return;
            PlayerHealth p = PlayerHealth.Current;
            if (p != null) Facing = p.Center.x >= _target.Center.x ? 1 : -1;
            // đang báo trước / ra đòn thì không khựng (chỉ Choáng cắt đòn); còn lại khựng ngắn rồi đuổi
            if (State == EnemyState.Patrol || State == EnemyState.Chase || State == EnemyState.Return || State == EnemyState.Recover)
            {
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
                    ResourcePickup.Spawn(definition.drops[i].resource, c, definition.drops[i].count, worldMask);
        }

        // ---------- Di chuyển trên đất ----------

        void Move(float selfVx, float knockVx, float dt)
        {
            Vector3 p = transform.position;
            float half = _target.Size.x * 0.5f;
            float midY = p.y + _target.Size.y * 0.5f;

            // tự đi: không bước khỏi mép vực
            if (selfVx != 0f && Grounded)
            {
                float dir = Mathf.Sign(selfVx);
                Vector3 probe = new Vector3(p.x + dir * (half + 0.1f) + selfVx * dt, p.y + 0.5f, 0f);
                if (!Physics.Raycast(probe, Vector3.down, 1.2f, worldMask, QueryTriggerInteraction.Ignore))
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
                    if (State == EnemyState.Patrol) _patrolDir = -_patrolDir;
                }
                p.x += dx;
            }

            // trọng lực, bám đất
            float fall = Mathf.Max(0f, -_vy * dt);
            if (_vy <= 0f && Physics.Raycast(new Vector3(p.x, p.y + 0.5f, 0f), Vector3.down, out RaycastHit ground,
                    0.5f + fall + 0.05f, worldMask, QueryTriggerInteraction.Ignore))
            {
                p.y = ground.point.y;
                _vy = 0f;
                Grounded = true;
            }
            else
            {
                Grounded = false;
                _vy = Mathf.Max(_vy - Gravity * dt, -MaxFall);
                p.y += _vy * dt;
            }
            transform.position = p;

            // rơi khỏi map
            if (p.y < _home.y - 40f) _target.TakeTrueDamage(_target.Armor.MaxHp, FeedKind.Damage);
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
