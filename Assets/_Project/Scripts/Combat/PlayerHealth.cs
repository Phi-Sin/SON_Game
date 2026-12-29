using System;
using SON.Core;
using SON.Enemies;
using SON.Player;
using SON.VFX;
using SON.World;
using UnityEngine;

namespace SON.Combat
{
    /// <summary>
    /// P2-12: máu của SON. Trúng đòn → mất máu (lá chắn đỡ trước), bị hất lùi, cắt chiêu đang vận, bất tử ngắn và nhấp nháy.
    /// Hết máu → ngã xuống, khóa điều khiển, sau <see cref="CombatTuningSO.deathDelay"/> giây hồi sinh ở Đài Hoa Nhụy
    /// đã chạm gần nhất (chưa chạm cái nào thì về điểm xuất phát): đầy máu + Spirit, quái trong scene về chỗ cũ.
    /// Rơi xuống vực: mất một phần máu rồi về chỗ đứng vững gần nhất (<see cref="PlayerFallRespawn"/>).
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    [DisallowMultipleComponent]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Current tự dọn qua OnDisable
    public class PlayerHealth : MonoBehaviour
    {
        const float BlinkRate = 14f;
        static readonly Color HurtColor = new Color(1f, 0.35f, 0.4f);

        PlayerCombat _combat;
        OriMovementController _controller;
        PlayerInputReader _reader;
        Renderer[] _renderers = Array.Empty<Renderer>();
        Vector3 _startPosition;
        float _invulnerable;
        float _deathTimer;
        bool _hidden;

        public static PlayerHealth Current { get; private set; }

        public bool IsDead { get; private set; }
        public float InvulnerableRemaining => _invulnerable;
        public bool Invulnerable => IsDead || _invulnerable > 0f || PlayerControl.Protected;
        public PlayerVitals Vitals => _combat.Vitals;
        CombatTuningSO Tuning => _combat.Tuning;

        /// <summary>Vùng nhận đòn: thân SON, gốc ở chân.</summary>
        public Rect Hurtbox
        {
            get
            {
                Vector2 size = _controller != null && _controller.Tuning != null ? _controller.Tuning.colliderSize : new Vector2(1f, 3f);
                Vector2 feet = transform.position;
                return new Rect(feet.x - size.x * 0.5f, feet.y, size.x, size.y);
            }
        }

        public Vector2 Center => Hurtbox.center;
        public PlayerMotor Motor => _controller != null ? _controller.Motor : null;

        /// <summary>Phần trừ vào máu của mỗi đòn trúng.</summary>
        public event Action<float> Damaged;
        public event Action Died;
        public event Action Respawned;
        /// <summary>Vừa rơi vực / trúng gai và được đưa về chỗ đứng vững.</summary>
        public event Action Fell;
        /// <summary>Có hoạt ảnh ngã riêng thì không ẩn hình lúc ngã xuống.</summary>
        public bool HideOnDeath { get; set; } = true;
        /// <summary>Chương chơi thật: GameFlow lo hồi sinh (có thể phải nạp lại khu có Đài Hoa đã lưu).</summary>
        public Action RespawnHandler { get; set; }

        void Awake()
        {
            _combat = GetComponent<PlayerCombat>();
            _controller = GetComponent<OriMovementController>();
            _reader = GetComponent<PlayerInputReader>();
            _startPosition = transform.position;
        }

        void Start() => CacheRenderers();

        public void CacheRenderers()
        {
            if (_controller.Visual != null) _renderers = _controller.Visual.GetComponentsInChildren<Renderer>(true);
        }

        void OnEnable() => Current = this;
        void OnDisable() { if (Current == this) Current = null; }

        /// <summary>Giáp đang mặc và thuốc: nhân sát thương và lực hất phải chịu.</summary>
        public float DamageTaken { get; set; } = 1f;
        public float KnockbackTaken { get; set; } = 1f;
        public float BuffTaken { get; set; } = 1f;

        /// <summary>
        /// Nhận một đòn từ <paramref name="source"/> (vị trí kẻ đánh, để hất ra xa). Bỏ qua nếu đang bất tử / đã ngã.
        /// <paramref name="knockback"/>: hệ số hất lùi của đòn. Trả về true nếu đòn có tác dụng.
        /// </summary>
        public bool TakeHit(float damage, ElementType element, Vector2 source, float knockback = 1f)
        {
            if (Invulnerable || _combat.Vitals == null || damage <= 0f) return false;
            CombatTuningSO t = Tuning;
            // thế đỡ của khiên / côn: không mất máu, có một thoáng bất tử để không bị đòn thứ hai của cùng cú đánh
            if (_combat.TryGuard(source)) { _invulnerable = Mathf.Max(_invulnerable, t.hurtInvulnerability * 0.4f); return false; }
            damage *= DamageTaken * BuffTaken;
            knockback *= KnockbackTaken;
            float toHp = Vitals.TakeDamage(damage);
            _combat.Interrupt();

            Vector2 c = Center;
            int dir = c.x >= source.x ? 1 : -1;
            _controller.Motor?.ApplyKnockback(new Vector2(dir * t.hurtKnockbackX * knockback, t.hurtKnockbackY * Mathf.Min(1f, knockback)), t.hurtControlLock);
            _invulnerable = t.hurtInvulnerability;
            HitstopService.Heavy();
            CombatFx.Hit(element, c, -dir, false);
            DamageNumbers.Spawn(c + Vector2.up * 1.2f, damage, HurtColor, false, '-');
            Damaged?.Invoke(toHp);

            if (Vitals.IsDead) Die();
            return true;
        }

        /// <summary>Rơi xuống vực: mất máu (không bị bất tử chặn) rồi về <paramref name="safePosition"/>.</summary>
        public void FallOut(Vector2 safePosition)
        {
            if (IsDead) return;
            Vitals.TakeDamage(Vitals.MaxHp * Tuning.fallDamagePercent);
            _controller.Teleport(safePosition);
            _combat.Interrupt();
            if (Vitals.IsDead) { Die(); return; }
            Fell?.Invoke();
            _invulnerable = Mathf.Max(_invulnerable, Tuning.hurtInvulnerability);
            DamageNumbers.Spawn(Center + Vector2.up * 1.2f, Vitals.MaxHp * Tuning.fallDamagePercent, HurtColor, false, '-');
        }

        /// <summary>Đưa về một chỗ đứng mà không mất máu (thử thách bắt làm lại).</summary>
        public void ReturnTo(Vector2 position)
        {
            if (IsDead) return;
            _controller.Teleport(position);
            _combat.Interrupt();
            Fell?.Invoke();
            _invulnerable = Mathf.Max(_invulnerable, Tuning.hurtInvulnerability);
        }

        /// <summary>Ngã xuống ngay (test, debug).</summary>
        public void Kill()
        {
            if (IsDead) return;
            Vitals.TakeDamage(Vitals.Hp + Vitals.Shield);
            Die();
        }

        void Die()
        {
            IsDead = true;
            _deathTimer = Tuning.deathDelay;
            _invulnerable = 0f;
            _combat.Interrupt();
            _combat.enabled = false;
            if (_reader != null) _reader.MovementLocked = true;
            _controller.Motor?.ApplyKnockback(Vector2.zero, Tuning.deathDelay);
            CombatFx.Play(CombatFx.Library != null ? CombatFx.Library.playerDeath : null, Center);
            SetVisible(!HideOnDeath);
            CombatFeed.Push(new FeedEntry { Position = Center + Vector2.up * 2f, Kind = FeedKind.Notice, Label = "SON ngã xuống…", Time = Time.time });
            Died?.Invoke();
        }

        /// <summary>Hồi sinh ngay ở Đài Hoa Nhụy gần nhất (hoặc điểm xuất phát).</summary>
        public void Respawn() => RespawnAt(RespawnPosition());

        public void RespawnAt(Vector3 at)
        {
            _controller.Teleport(at);
            Vitals.RestoreAll();
            IsDead = false;
            _combat.enabled = true;
            if (_reader != null) _reader.MovementLocked = false;
            _invulnerable = Tuning.respawnInvulnerability;
            SetVisible(true);
            EnemyController.ResetAll();
            CombatFx.Play(CombatFx.Library != null ? CombatFx.Library.respawn : null, at);
            string where = BloomShrine.Current != null ? "Hồi sinh ở Đài Hoa Nhụy" : "Hồi sinh";
            CombatFeed.Push(new FeedEntry { Position = at + Vector3.up * 4f, Kind = FeedKind.Notice, Label = where, Time = Time.time });
            Respawned?.Invoke();
        }

        Vector3 RespawnPosition()
        {
            if (BloomShrine.Current != null) return BloomShrine.Current.RespawnPosition;
            if (PlayerSpawnPoint.Last != null) return PlayerSpawnPoint.Last.transform.position;
            return _startPosition;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (IsDead)
            {
                if (_deathTimer > 0f && (_deathTimer -= dt) <= 0f)
                {
                    if (RespawnHandler != null) RespawnHandler();
                    else Respawn();
                }
                return;
            }
            if (_invulnerable > 0f)
            {
                _invulnerable -= dt;
                SetVisible(_invulnerable <= 0f || Mathf.Repeat(Time.time * BlinkRate, 1f) < 0.55f);
            }
            else if (_hidden) SetVisible(true);
        }

        void SetVisible(bool visible)
        {
            _hidden = !visible;
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null) _renderers[i].enabled = visible;
        }
    }
}
