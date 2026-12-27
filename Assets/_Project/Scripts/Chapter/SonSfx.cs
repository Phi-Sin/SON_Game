using SON.Combat;
using SON.Core;
using SON.Player;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Tiếng động của SON: nghe sự kiện từ bộ di chuyển, chiến đấu, máu rồi phát theo khóa (thiếu file thì im).</summary>
    [RequireComponent(typeof(OriMovementController))]
    public class SonSfx : MonoBehaviour
    {
        const float StepDistance = 3.1f;
        OriMovementController _c;
        PlayerCombat _combat;
        PlayerHealth _health;
        PlayerStateMachine _machine;
        bool _grounded = true, _wet;
        float _walked, _lastX;

        void Awake()
        {
            _c = GetComponent<OriMovementController>();
            _combat = GetComponent<PlayerCombat>();
            _health = GetComponent<PlayerHealth>();
        }

        void Start()
        {
            _machine = _c.StateMachine;
            if (_machine != null) _machine.StateChanged += OnState;
            _lastX = transform.position.x;
        }

        void OnDestroy() { if (_machine != null) _machine.StateChanged -= OnState; }

        void OnEnable()
        {
            if (_combat != null) { _combat.Attacked += OnAttack; _combat.Casted += OnCast; _combat.ReactionTriggered += OnReaction; _combat.Swapped += OnSwap; _combat.Fired += OnFire; _combat.Guarded += OnGuard; }
            if (_health != null) _health.Damaged += OnHurt;
        }

        void OnDisable()
        {
            if (_combat != null) { _combat.Attacked -= OnAttack; _combat.Casted -= OnCast; _combat.ReactionTriggered -= OnReaction; _combat.Swapped -= OnSwap; _combat.Fired -= OnFire; _combat.Guarded -= OnGuard; }
            if (_health != null) _health.Damaged -= OnHurt;
        }

        void OnState(PlayerState from, PlayerState to)
        {
            switch (to)
            {
                case PlayerState.Jump: AudioDirector.Play("son_jump", 0.7f); break;
                case PlayerState.Dash: AudioDirector.Play("son_dash", 0.8f); break;
                case PlayerState.Bash: AudioDirector.Play("son_bash"); break;
                case PlayerState.WallCling: AudioDirector.Play("son_wall", 0.6f); break;
            }
        }

        void OnAttack(int step, ElementType element) => AudioDirector.Play(element switch
        {
            ElementType.Kim => "son_attack_kim", ElementType.Moc => "son_attack_moc", ElementType.Tho => "son_attack_tho",
            ElementType.Thuy => "son_attack_thuy", ElementType.Hoa => "son_attack_hoa", _ => "son_attack",
        }, 0.85f);
        void OnCast(bool ultimate) => AudioDirector.Play(ultimate ? "son_ultimate" : "son_skill");
        void OnReaction(SynergyReaction r, Vector3 at) => AudioDirector.Play("son_reaction");
        void OnSwap(int slot) => AudioDirector.Play("son_swap", 0.7f);
        void OnGuard() => AudioDirector.Play("son_guard", 0.8f);
        // mỗi vũ khí xa một tiếng: son_shot_cung, son_shot_no, son_shot_sung, son_shot_phao
        void OnFire(Vector2 at) { if (_combat.Held.weapon != null) AudioDirector.Play(_combat.Held.weapon.ShotSound, 0.8f); }
        void OnHurt(float damage) => AudioDirector.Play("son_hurt");

        void Update()
        {
            bool wet = _c.Motor != null && _c.Motor.Environment.InWater;
            if (wet != _wet) { _wet = wet; AudioDirector.Play(wet ? "son_dive" : "water_splash", 0.8f); }
            AudioDirector.Underwater = wet && _c.Motor.Environment.WaterSurfaceY > transform.position.y + 3.4f;
            bool g = _c.Motor != null && _c.Motor.Grounded;
            if (g && !_grounded) AudioDirector.Play("son_land", 0.6f);
            _grounded = g;
            float x = transform.position.x, d = Mathf.Abs(x - _lastX);
            _lastX = x;
            if (!g || d > 3f) { _walked = 0f; return; }
            _walked += d;
            if (_walked < StepDistance) return;
            _walked = 0f;
            AudioDirector.Play("son_step", 0.4f, 0.1f);
        }
    }
}
