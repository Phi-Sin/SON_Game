using SON.Combat;
using SON.Core;
using SON.Enemies;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Hình sprite của quái: chọn clip theo trạng thái <see cref="EnemyController"/>, báo trước đòn chạy đúng thời gian báo,
    /// chớp trắng khi trúng đòn, ánh đỏ khi báo trước, tối đi khi choáng, mờ hẳn khi bị hạ. Kèm thanh giáp / máu nhỏ trên đầu.
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    public class EnemySpriteView : MonoBehaviour
    {
        [SerializeField] SpriteActor actor;
        [SerializeField] VfxClipSO idle, walk, wind, attack, hurt;

        static readonly int FlashId = Shader.PropertyToID("_Flash");
        static readonly Color Alert = new Color(1f, 0.28f, 0.16f);
        EnemyController _c;
        CombatTarget _t;
        MaterialPropertyBlock _block;
        static readonly Color[] s_hues = { Color.white, new Color(0.62f, 0.76f, 1f), new Color(0.6f, 1f, 0.45f), new Color(1f, 0.8f, 0.36f), new Color(0.4f, 0.85f, 1f), new Color(1f, 0.5f, 0.32f) };
        float _fade = 1f;
        float _appear = 1f;
        EnemyState _heard;
        Color _lastFlash = new Color(-1f, 0f, 0f, 0f);

        public void Configure(SpriteActor a, VfxClipSO idleClip, VfxClipSO walkClip, VfxClipSO windClip, VfxClipSO attackClip, VfxClipSO hurtClip)
        {
            actor = a;
            idle = idleClip; walk = walkClip; wind = windClip; attack = attackClip; hurt = hurtClip;
        }

        void Awake()
        {
            _c = GetComponent<EnemyController>();
            _t = GetComponent<CombatTarget>();
            _block = new MaterialPropertyBlock();
        }

        void OnEnable()
        {
            _appear = 0f;
            _t.Hit += OnHit;
            _t.Shattered += OnShatter;
        }

        void OnDisable()
        {
            _t.Hit -= OnHit;
            _t.Shattered -= OnShatter;
        }

        void OnHit(CombatTarget t, HitReport r) => AudioDirector.PlayAt(r.Blocked ? "enemy_block" : r.Killed ? "enemy_death" : r.Outcome.ArmorHeal > 0f ? "enemy_absorb" : t.Armor.IsBroken ? "enemy_hit" : "enemy_hit_armor", t.Center);
        void OnShatter(CombatTarget t) => AudioDirector.PlayAt("enemy_shatter", t.Center);

        void Hear(EnemyState now)
        {
            if (now == _heard) return;
            _heard = now;
            if (now == EnemyState.Alerted) AudioDirector.PlayAt("enemy_spot", _t.Center, 0.8f);
            else if (now == EnemyState.Telegraph) AudioDirector.PlayAt("enemy_warn", _t.Center, 0.7f);
            else if (now == EnemyState.Attack) AudioDirector.PlayAt(_c.CurrentAttack.kind == EnemyAttackKind.Shoot ? "enemy_shoot" : "enemy_attack", _t.Center, 0.8f);
        }

        void LateUpdate()
        {
            if (actor == null || _t.Armor == null) return;
            float dt = Time.deltaTime;
            bool alive = _t.IsAlive;
            Hear(_c.State);
            if (alive && _c.Hunting) AudioDirector.Threat();
            _fade = Mathf.MoveTowards(_fade, alive ? 1f : 0f, dt * (alive ? 8f : 5f));
            _appear = Mathf.MoveTowards(_appear, 1f, dt * 3f);
            SpriteRenderer r = actor.Renderer;
            if (r.enabled != _fade > 0.01f) r.enabled = _fade > 0.01f;
            if (!r.enabled) return;

            Color flash = new Color(1f, 1f, 1f, 1f - _appear);
            switch (_c.State)
            {
                case EnemyState.Telegraph:
                {
                    float k = _c.StateTime / Mathf.Max(0.05f, _c.TelegraphTime);
                    actor.Scrub(wind != null ? wind : idle, k);
                    flash = Alert;
                    flash.a = (0.18f + 0.3f * k) * (0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.Lerp(18f, 42f, k)));
                    break;
                }
                case EnemyState.Attack: actor.Scrub(attack != null ? attack : idle, _c.CurrentAttack.active > 0f ? _c.StateTime / _c.CurrentAttack.active : 1f); break;
                case EnemyState.Recover: break; // giữ khung cuối của đòn
                case EnemyState.Flinch:
                case EnemyState.Stunned:
                case EnemyState.Dead: actor.Play(hurt != null ? hurt : idle); break;
                case EnemyState.Chase:
                case EnemyState.Return:
                case EnemyState.Patrol:
                    actor.Play(walk != null && (_c.Definition.roams ? _c.Moving : _c.Definition.patrolRadius > 0f || _c.State != EnemyState.Patrol) ? walk : idle);
                    break;
                case EnemyState.Search: actor.Play(_c.Moving && walk != null ? walk : idle); break;
                default: actor.Play(idle); break;
            }

            Color c = Color.white;
            if (_c.Definition != null && _c.Definition.IsMutant)
            {
                // quái hai màu: nhuộm theo hệ đang mang, lúc đổi thì chớp dần sang màu kia
                c = Color.Lerp(s_hues[(int)_t.Element], s_hues[(int)_c.NextElement], _c.ShiftProgress);
                if (_c.State == EnemyState.Shift) flash = new Color(1f, 1f, 1f, 0.35f + 0.35f * Mathf.Sin(Time.time * 26f));
            }
            if (_t.Armor.IsBroken) c = Color.Lerp(c, new Color(1f, 0.72f, 0.62f), 0.5f);
            if (_t.IsStunned && Mathf.Repeat(Time.time * 8f, 1f) < 0.5f) c *= 0.7f;
            if (_t.BurnRemaining > 0f) c = Color.Lerp(c, new Color(1f, 0.6f, 0.35f), 0.35f + 0.25f * Mathf.Sin(Time.time * 20f));
            c.a = _fade;
            r.color = c;
            if (_t.HitFlash > 0f) flash = new Color(1f, 1f, 1f, 0.85f);
            if (flash == _lastFlash) return;
            _lastFlash = flash;
            r.GetPropertyBlock(_block);
            _block.SetColor(FlashId, flash);
            r.SetPropertyBlock(_block);
        }
    }
}
