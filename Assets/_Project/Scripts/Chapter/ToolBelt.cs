using SON.Combat;
using SON.Core;
using SON.Player;
using SON.Progression;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Thắt lưng của SON: phím 1 đến 4 dùng thuốc, đặt bẫy, ném lọ. Thuốc có tác dụng một lúc rồi hết.</summary>
    [RequireComponent(typeof(PlayerHealth))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Current tự dọn qua OnDisable
    public class ToolBelt : MonoBehaviour
    {
        const float Gap = 0.35f;
        PlayerHealth _health;
        PlayerCombat _combat;
        readonly float[] _left = new float[3], _full = new float[3];
        float _spiritRate, _wait;
        int _pad;

        public static ToolBelt Current { get; private set; }
        /// <summary>Phần còn lại 0..1 của thuốc đang ngấm; 0 = không có.</summary>
        public float Buff(ToolKind k) { int i = Index(k); return i < 0 || _full[i] <= 0f ? 0f : Mathf.Clamp01(_left[i] / _full[i]); }
        /// <summary>Phím đang chọn trên tay cầm (0..3).</summary>
        public int PadKey => _pad;

        static int Index(ToolKind k) => k == ToolKind.Rage ? 0 : k == ToolKind.Skin ? 1 : k == ToolKind.Mist ? 2 : -1;

        void Awake() { _health = GetComponent<PlayerHealth>(); _combat = GetComponent<PlayerCombat>(); }
        void OnEnable() { Current = this; _health.Died += Clear; }
        void OnDisable() { if (Current == this) Current = null; _health.Died -= Clear; }

        /// <summary>Hết mọi thuốc đang ngấm (ngã xuống, chơi mới).</summary>
        public void Clear()
        {
            for (int i = 0; i < _left.Length; i++) _left[i] = 0f;
            _combat.BuffDamage = 1f;
            _health.BuffTaken = 1f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_wait > 0f) _wait -= dt;
            for (int i = 0; i < _left.Length; i++)
            {
                if (_left[i] <= 0f) continue;
                if (i == 2) _health.Vitals.GainSpirit(_spiritRate * dt);
                if ((_left[i] -= dt) > 0f) continue;
                if (i == 0) _combat.BuffDamage = 1f;
                else if (i == 1) _health.BuffTaken = 1f;
            }
            if (GameFlow.State != GameFlow.Mode.Playing || PlayerControl.Blocked || _health.IsDead || Time.timeScale <= 0f) return;
            if (GameInput.PadNext) _pad = (_pad + 1) % 4;
            for (int k = 0; k < 4; k++) if (GameInput.Quick(k) || (k == _pad && GameInput.PadUse)) { Use(WorldState.Data.quick[k]); return; }
        }

        /// <summary>Dùng một món. Trả về false nếu hết hoặc chưa dùng được.</summary>
        public bool Use(int tool)
        {
            CraftingSO c = CraftingSO.Current;
            if (c == null || tool < 0 || tool >= c.tools.Length || _wait > 0f) return false;
            ref ToolItem t = ref c.tools[tool];
            if (WorldState.Data.tools[tool] <= 0) { ChapterUI.Toast("Hết " + t.displayName); return false; }
            Vector2 feet = _health.transform.position;
            int dir = _combat.Facing;
            switch (t.kind)
            {
                case ToolKind.Heal:
                    if (_health.Vitals.Hp >= _health.Vitals.MaxHp - 0.5f) return false;
                    float heal = _health.Vitals.MaxHp * t.value;
                    _health.Vitals.Heal(heal);
                    DamageNumbers.Spawn(_health.Center + Vector2.up * 1.4f, heal, t.color, false, '+');
                    VfxPool.Play(SpriteBankSO.Fx("react_bloom"), _health.Center, false, 0f, _health.transform);
                    AudioDirector.Play("flask_heal");
                    break;
                case ToolKind.Rage: Drink(0, t); _combat.BuffDamage = 1f + t.value; break;
                case ToolKind.Skin: Drink(1, t); _health.BuffTaken = 1f - t.value; break;
                case ToolKind.Mist: Drink(2, t); _spiritRate = t.value; break;
                case ToolKind.Spikes:
                case ToolKind.Resin:
                    if (_health.Motor == null || !_health.Motor.Grounded) { ChapterUI.Toast("Phải đứng trên đất mới đặt được bẫy"); return false; }
                    Trap.Place(t, feet + new Vector2(dir * 1.4f, 0f), _combat);
                    AudioDirector.Play("crate_hit");
                    break;
                case ToolKind.Spores:
                    Trap.Throw(t, _health.Center + new Vector2(dir * 0.6f, 0.6f), dir, _combat);
                    AudioDirector.Play("son_dash", 0.6f);
                    break;
            }
            WorldState.Data.tools[tool]--;
            _wait = Gap;
            return true;
        }

        void Drink(int i, in ToolItem t)
        {
            _left[i] = _full[i] = t.duration;
            VfxPool.Play(SpriteBankSO.Fx("react_condense"), _health.Center, false, 0f, _health.transform, t.color, 0);
            AudioDirector.Play("flask_drink");
        }
    }
}
