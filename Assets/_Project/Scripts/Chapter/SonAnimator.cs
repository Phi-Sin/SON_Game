using SON.Combat;
using SON.Core;
using SON.Player;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Hoạt ảnh sprite của SON: suy trạng thái từ <see cref="PlayerMotor"/>, chèn đòn đánh, kỹ năng, trúng đòn, ngã, nghỉ ở đài.
    /// Kèm nhún thân khi nhảy / chạm đất và vệt mờ khi dash (tạo sẵn, không cấp phát khi chạy).
    /// </summary>
    [RequireComponent(typeof(SpriteActor))]
    [DefaultExecutionOrder(20)]
    public class SonAnimator : MonoBehaviour
    {
        const int GhostCount = 6;
        SpriteActor _actor;
        OriMovementController _controller;
        PlayerCombat _combat;
        PlayerHealth _health;
        VfxClipSO _idle, _run, _jump, _fall, _land, _dash, _wall, _climb, _cast, _hurt, _death, _rest;
        readonly VfxClipSO[] _attack = new VfxClipSO[3], _attackKim = new VfxClipSO[3];
        readonly SpriteRenderer[] _ghosts = new SpriteRenderer[GhostCount];
        readonly float[] _ghostLife = new float[GhostCount];
        float _ghostTimer;
        int _nextGhost;
        VfxClipSO _action;
        bool _move;
        float _actionSpeed = 1f;
        float _actionTime;
        bool _wasGrounded = true;
        float _landTime;
        float _squash;
        Transform _body;

        /// <summary>Cutscene / nghỉ ở đài ép một clip (null = trả lại).</summary>
        public VfxClipSO Override { get; set; }
        public SpriteActor Actor => _actor;
        /// <summary>Đang chạy một động tác vũ khí (đòn, thu thế, tráo, kỹ năng).</summary>
        public bool InMove => _move && _action != null && _actor.Clip == _action;

        void Awake()
        {
            _actor = GetComponent<SpriteActor>();
            _body = transform;
            _controller = GetComponentInParent<OriMovementController>();
            _combat = GetComponentInParent<PlayerCombat>();
            _health = GetComponentInParent<PlayerHealth>();
            _idle = SpriteBankSO.Get("son_idle"); _run = SpriteBankSO.Get("son_run"); _jump = SpriteBankSO.Get("son_jump");
            _fall = SpriteBankSO.Get("son_fall"); _land = SpriteBankSO.Get("son_land"); _dash = SpriteBankSO.Get("son_dash");
            _wall = SpriteBankSO.Get("son_wall"); _climb = SpriteBankSO.Get("son_climb"); _cast = SpriteBankSO.Get("son_cast");
            _hurt = SpriteBankSO.Get("son_hurt"); _death = SpriteBankSO.Get("son_death"); _rest = SpriteBankSO.Get("son_rest");
            for (int i = 0; i < 3; i++)
            {
                _attack[i] = SpriteBankSO.Get("son_attack" + (i + 1));
                _attackKim[i] = SpriteBankSO.Get("son_attack" + (i + 1) + "_kim");
            }
            var root = new GameObject("[DashGhosts]");
            DontDestroyOnLoad(root);
            for (int i = 0; i < GhostCount; i++)
            {
                var g = new GameObject("DashGhost");
                g.transform.SetParent(root.transform, false);
                _ghosts[i] = g.AddComponent<SpriteRenderer>();
                _ghosts[i].sharedMaterial = _actor.Renderer.sharedMaterial;
                _ghosts[i].sortingOrder = SortOrder.Player - 1;
                _ghosts[i].enabled = false;
            }
            if (_health != null) _health.HideOnDeath = false;
        }

        void OnEnable()
        {
            if (_combat != null) { _combat.Attacked += OnAttack; _combat.Casted += OnCast; _combat.MovePlayed += OnMove; _combat.MoveCancelled += OnMoveCancelled; }
            if (_health != null) { _health.Damaged += OnHurt; _health.Respawned += OnRespawn; }
        }

        void OnDisable()
        {
            if (_combat != null) { _combat.Attacked -= OnAttack; _combat.Casted -= OnCast; _combat.MovePlayed -= OnMove; _combat.MoveCancelled -= OnMoveCancelled; }
            if (_health != null) { _health.Damaged -= OnHurt; _health.Respawned -= OnRespawn; }
        }

        void OnMove(VfxClipSO c, float speed, bool trail)
        {
            if (c == null) return;
            Act(c);
            _move = true;
            _actionSpeed = Mathf.Max(0.1f, speed);
            _actionTime = c.Duration / _actionSpeed;
        }
        void OnMoveCancelled() { if (_move) { _action = null; _move = false; } }
        void OnAttack(int beat, ElementType e) { if (!_combat.Armed) Act(e == ElementType.Kim ? _attackKim[beat % 3] : _attack[beat % 3]); }
        void OnCast(bool ultimate) { if (!_combat.Armed) Act(_cast); }
        void OnHurt(float amount) => Act(_hurt);
        void OnRespawn() { _action = null; Override = null; _actor.Play(_idle, true); }

        void Act(VfxClipSO c)
        {
            if (c == null) return;
            _action = c;
            _move = false;
            _actionSpeed = 1f;
            _actionTime = c.Duration;
            _actor.Play(c, true);
        }

        public VfxClipSO RestClip => _rest;

        void LateUpdate()
        {
            PlayerMotor m = _controller != null ? _controller.Motor : null;
            if (m == null) return;
            float dt = Time.deltaTime;
            _actor.Speed = 1f;

            if (m.Grounded && !_wasGrounded) { _landTime = _land != null ? _land.Duration : 0f; _squash = 1f; }
            _wasGrounded = m.Grounded;
            if (m.JumpedThisStep) _squash = -0.8f;
            if (_landTime > 0f) _landTime -= dt;
            if (_actionTime > 0f && (_actionTime -= dt) <= 0f) _action = null;

            if (_health != null && _health.IsDead) _actor.Play(_death);
            else if (Override != null) _actor.Play(Override);
            else if (_action != null && !(m.IsDashing && _action != _hurt && !_combat.Casting)) { _actor.Speed = _actionSpeed; }
            else if (m.IsDashing) { _action = null; _actor.Play(_dash); }
            else if (m.IsWallClinging)
            {
                float vy = m.Velocity.y;
                if (Mathf.Abs(vy) > 0.4f) { _actor.Play(_climb); _actor.Speed = vy > 0f ? 1f : -1f; }
                else _actor.Play(_wall);
            }
            else if (!m.Grounded) _actor.Play(m.Velocity.y > 1f ? _jump : _fall);
            else if (Mathf.Abs(m.Velocity.x) > 0.5f)
            {
                _actor.Play(_run);
                _actor.Speed = Mathf.Clamp(Mathf.Abs(m.Velocity.x) / 7.5f, 0.5f, 1.2f);
            }
            else _actor.Play(_landTime > 0f ? _land : _idle);

            // nhún thân: dẹt khi chạm đất, dài ra khi bật
            _squash = Mathf.MoveTowards(_squash, 0f, dt * 7f);
            Vector3 s = _body.localScale;
            s.y = 1f - _squash * 0.1f;
            s.x = Mathf.Sign(s.x == 0f ? 1f : s.x) * (1f + _squash * 0.08f);
            _body.localScale = s;

            Ghosts(m, dt);
        }

        void Ghosts(PlayerMotor m, float dt)
        {
            if (m.IsDashing && (_ghostTimer -= dt) <= 0f)
            {
                _ghostTimer = 0.035f;
                SpriteRenderer g = _ghosts[_nextGhost];
                g.sprite = _actor.Renderer.sprite;
                g.transform.position = _body.position;
                g.transform.localScale = _body.lossyScale;
                g.enabled = true;
                _ghostLife[_nextGhost] = 1f;
                _nextGhost = (_nextGhost + 1) % GhostCount;
            }
            Color tint = _combat != null && _combat.Stance != null ? Elements.Color(_combat.Stance.Current) : Color.white;
            for (int i = 0; i < GhostCount; i++)
            {
                if (_ghostLife[i] <= 0f) continue;
                _ghostLife[i] -= dt * 4.5f;
                if (_ghostLife[i] <= 0f) { _ghosts[i].enabled = false; continue; }
                tint.a = _ghostLife[i] * 0.55f;
                _ghosts[i].color = tint;
            }
        }
    }
}
