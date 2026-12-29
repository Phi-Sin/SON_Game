using System;
using SON.Combat;
using SON.Player;
using UnityEngine;

namespace SON.Chapter
{
    public enum ChaseKind { Storm, Thorn, Cave, Tide, Lava }

    /// <summary>
    /// Thử Thách Đền (spec §7.2): một thứ đuổi theo SON dọc một trục. Bước qua vạch thì nó tới, chạm vào thì về đầu chặng và làm lại ngay,
    /// lấy được phần thưởng (cờ <see cref="doneFlag"/>) thì nó rút hẳn. Hình vẽ là một tấm che khung hình đọc biến toàn cục <c>_SonChase</c>.
    /// </summary>
    public class ChaseTrial : MonoBehaviour
    {
        static readonly int Front = Shader.PropertyToID("_SonChase");
        [SerializeField] Rect area;
        [SerializeField] Vector2 dir = Vector2.right;
        [SerializeField] ChaseKind kind;
        [SerializeField] float speed = 5f;
        [SerializeField] float trigger = 24f;
        [SerializeField] string doneFlag;
        [SerializeField] Vector2 startPoint;
        [SerializeField] ChaseTuningSO tuning;
        [SerializeField] GameObject view;
        [SerializeField] ParticleSystem bits;
        [SerializeField] Color bitColor = Color.white;
        float _level, _time, _roar, _bits;
        bool _running, _leaving;
        string _roarKey;
        Vector2 _back;
        int _stage;
        PlayerFallRespawn _feet;
        PlayerHealth _player;

        public static ChaseTrial Current { get; private set; }
        public bool Running => _running;
        /// <summary>SON còn cách nó bao xa (u).</summary>
        public float Gap { get; private set; }
        public int Retries { get; private set; }
        public int Stage => _stage;

        public void Configure(Rect r, Vector2 d, ChaseKind k, float s, float start, string flag, Vector2 back, ChaseTuningSO t, GameObject v, ParticleSystem p, Color c)
        { area = r; dir = d; kind = k; speed = s; trigger = start; doneFlag = flag; startPoint = back; tuning = t; view = v; bits = p; bitColor = c; }

        float First => dir.x + dir.y > 0f ? Vector2.Dot(area.min, dir) : Vector2.Dot(area.max, dir);
        float Last => dir.x + dir.y > 0f ? Vector2.Dot(area.max, dir) : Vector2.Dot(area.min, dir);

        void OnEnable() { Current = this; _roarKey = "chase_" + kind.ToString().ToLowerInvariant(); _back = startPoint; _stage = 0; Hide(); }
        void OnDisable() { if (_player != null) _player.Fell -= OnFell; if (Current == this) Current = null; Shader.SetGlobalVector(Front, new Vector4(-9999f, 1f, 0f, 0f)); }

        void Hide()
        {
            _running = _leaving = false;
            _level = First - 6f;
            Gap = float.PositiveInfinity;
            if (view != null) view.SetActive(false);
        }

        void Update()
        {
            PlayerHealth p = PlayerHealth.Current;
            if (p == null || p.Vitals == null) return;
            if (_player != p) { if (_player != null) _player.Fell -= OnFell; _player = p; _feet = p.GetComponent<PlayerFallRespawn>(); p.Fell += OnFell; }
            float dt = Time.deltaTime;
            if (WorldState.Has(doneFlag))
            {
                if (!_running && !_leaving) return;
                _running = false; _leaving = true;
                _level -= tuning.retreat * dt;
                Shader.SetGlobalVector(Front, new Vector4(_level, dir.x, dir.y, 1f));
                if (_level < First - 6f) Hide();
                return;
            }
            Vector2 c = p.Center;
            float at = Vector2.Dot(c, dir);
            bool inside = area.Contains(c);
            if (!_running)
            {
                if (!inside || p.IsDead || PlayerControl.Blocked || at < First + trigger) return;
                bool first = Retries == 0;
                _running = true;
                _time = _roar = _bits = 0f;
                _level = Mathf.Max(First, at - tuning.Breather(dir));
                view.SetActive(true);
                AudioDirector.Play("trial_start");
                if (first) ChapterUI.Toast(Story.Text("chase." + kind.ToString().ToLowerInvariant()));
            }
            if (p.IsDead) return;
            _time += dt;
            float pace = speed * (tuning.rampUp > 0f ? Mathf.Clamp01(0.35f + _time / tuning.rampUp) : 1f);
            _level = Mathf.Min(Mathf.Max(_level + pace * dt, inside ? at - tuning.Leash(dir) : _level), Last);
            Rect body = p.Hurtbox;
            float tail = dir.x > 0f ? body.xMin : dir.x < 0f ? -body.xMax : dir.y > 0f ? body.yMin : -body.yMax;
            Gap = tail - _level;
            Shader.SetGlobalVector(Front, new Vector4(_level, dir.x, dir.y, 1f));
            // qua mỗi chặng thì nhớ chỗ đứng vững gần nhất
            int stage = Mathf.FloorToInt((at - First) / (Last - First) * tuning.stages);
            if (inside && stage > _stage && stage < tuning.stages && _feet != null && Vector2.Dot(_feet.SafePosition, dir) > First + (Last - First) * stage / tuning.stages)
            {
                _stage = stage; _back = _feet.SafePosition;
                AudioDirector.Play("prop_chime", 0.8f);
                ChapterUI.Toast("Qua chặng " + stage + "/" + tuning.stages);
            }
            Feel(p, dt);
            if (Gap < -tuning.grace && inside || p.Vitals.Hp < p.Vitals.MaxHp * tuning.mercy) Caught(p);
        }

        void Feel(PlayerHealth p, float dt)
        {
            float close = Mathf.Clamp01(1f - (Gap - 2f) / tuning.near);
            AudioDirector.Threat();
            if ((_roar -= dt) <= 0f)
            {
                _roar = tuning.roarEvery * (1f - 0.35f * close);
                AudioDirector.Play(_roarKey, tuning.roarVolume * (0.35f + 0.65f * close), 0.1f);
            }
            if (close > 0f) ScreenShake.Kick(tuning.shake * (0.3f + 0.7f * close));
            if (bits == null || tuning.debris <= 0f) return;
            _bits += dt * tuning.debris;
            Vector2 side = new Vector2(-dir.y, dir.x);
            float across = Vector2.Dot(p.Center, side);
            while (_bits >= 1f)
            {
                _bits -= 1f;
                var e = new ParticleSystem.EmitParams();
                Vector2 at = dir * (_level + UnityEngine.Random.Range(-3f, 0.5f)) + side * (across + UnityEngine.Random.Range(-22f, 22f));
                e.position = new Vector3(at.x, at.y, -0.6f);
                Vector2 v = dir * UnityEngine.Random.Range(3f, 11f) + side * UnityEngine.Random.Range(-4f, 4f);
                e.velocity = new Vector3(v.x, v.y, 0f);
                e.startSize = UnityEngine.Random.Range(0.16f, 0.62f);
                e.startLifetime = UnityEngine.Random.Range(0.5f, 1.3f);
                e.startColor = Color.Lerp(bitColor, Color.white, UnityEngine.Random.value * 0.3f);
                bits.Emit(e, 1);
            }
        }

        /// <summary>Dính gai rồi về chỗ đứng cũ: thứ đuổi theo cũng khựng lại, nếu không thì về tới nơi là bị bắt ngay.</summary>
        void OnFell() { if (_running && _player != null) _level = Mathf.Min(_level, Vector2.Dot(_player.Center, dir) - tuning.Breather(dir)); }

        void Caught(PlayerHealth p)
        {
            Retries++;
            AudioDirector.Play(kind == ChaseKind.Tide ? "water_splash" : kind == ChaseKind.Lava ? "hazard_lava" : "hazard_spikes");
            p.Vitals.RestoreAll(); // làm lại từ đầu với đủ máu: đền thử chân chứ không thử máu
            _running = false;
            p.ReturnTo(_back);
            if (_feet != null) _feet.SetSafe(_back);
            Hide();
        }
    }
}
