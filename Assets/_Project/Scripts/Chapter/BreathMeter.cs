using System.Collections.Generic;
using SON.Combat;
using SON.Core;
using SON.Player;
using SON.Traversal;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Dưỡng khí khi lặn: mỗi khu có nước sâu có một cái. Lặn dưới mặt nước thì cạn dần, ngoi lên hoặc chạm bong bóng khí
    /// (<see cref="AirBubble"/>) thì đầy lại; cạn hẳn thì mất máu từng nhịp. Có nguyên tố Thủy thì thở được lâu gấp đôi.
    /// </summary>
    public class BreathMeter : MonoBehaviour
    {
        [SerializeField, Min(1f)] float seconds = 24f;
        [SerializeField, Min(0.1f)] float chokeEvery = 1.4f, chokeDamage = 11f;
        const int Dots = 10;
        readonly SpriteRenderer[] _dot = new SpriteRenderer[Dots];
        float _air = 1f, _choke, _show;

        public static BreathMeter Current { get; private set; }
        /// <summary>Dưỡng khí còn lại 0..1.</summary>
        public float Air => _air;
        public void Refill() => _air = 1f;
        /// <summary>Đặt dưỡng khí (test dùng).</summary>
        public void Set(float air) => _air = Mathf.Clamp01(air);

        void OnEnable() => Current = this;
        void OnDisable() { if (Current == this) Current = null; }

        void Start()
        {
            Sprite s = SpriteBankSO.Frame("fx_glow");
            for (int i = 0; i < Dots; i++)
            {
                var g = new GameObject("Air" + i);
                g.transform.SetParent(transform, false);
                g.transform.localScale = Vector3.one * (0.95f / Mathf.Max(0.01f, s.bounds.size.x));
                _dot[i] = g.AddComponent<SpriteRenderer>();
                _dot[i].sprite = s;
                if (SpriteBankSO.Current != null) _dot[i].sharedMaterial = SpriteBankSO.Current.additive;
                _dot[i].sortingOrder = SortOrder.Foreground + 2;
                _dot[i].enabled = false;
            }
        }

        void Update()
        {
            PlayerHealth p = PlayerHealth.Current;
            if (p == null) return;
            float dt = Time.deltaTime;
            Vector2 c = p.Center;
            EnvironmentSample e = EnvironmentVolume.Sample(c);
            bool under = e.InWater && c.y < e.WaterSurfaceY - 1.4f && !p.IsDead;
            if (under && !PlayerControl.Blocked)
            {
                bool gill = PlayerAbilities.Current != null && PlayerAbilities.Current.Set != null && (PlayerAbilities.Current.Set.ElementMask & Elements.Bit(ElementType.Thuy)) != 0;
                float was = _air;
                _air = Mathf.Max(0f, _air - dt / (seconds * (gill ? 2f : 1f)));
                if (was > 0.25f && _air <= 0.25f) { AudioDirector.Play("qte_miss", 0.6f); ChapterUI.Toast("Sắp hết hơi! Tìm bong bóng khí hoặc ngoi lên"); }
                if (_air <= 0f && (_choke -= dt) <= 0f) { _choke = chokeEvery; p.TakeHit(chokeDamage, ElementType.Thuy, c + Vector2.down, 0f); }
            }
            else if (!under) { _air = Mathf.MoveTowards(_air, 1f, dt * 1.6f); _choke = 0f; }
            _show = Mathf.MoveTowards(_show, _air < 0.999f ? 1f : 0f, dt * 3f);
            for (int i = 0; i < Dots; i++)
            {
                SpriteRenderer r = _dot[i];
                r.enabled = _show > 0.01f;
                if (!r.enabled) continue;
                float a = Mathf.Lerp(160f, 20f, i / (Dots - 1f)) * Mathf.Deg2Rad, fill = Mathf.Clamp01(_air * Dots - i);
                r.transform.position = new Vector3(c.x + Mathf.Cos(a) * 2.7f, c.y + Mathf.Sin(a) * 2.7f, -1.2f);
                Color q = _air < 0.25f ? new Color(1f, 0.5f, 0.45f) : new Color(0.6f, 0.95f, 1f);
                q.a = _show * (0.12f + 0.88f * fill) * (_air < 0.25f ? 0.65f + 0.35f * Mathf.Sin(Time.time * 12f) : 1f);
                r.color = q;
            }
        }
    }

    /// <summary>Bong bóng khí dưới nước: chạm vào thì thở đầy lại, vỡ ra rồi mọc lại sau vài giây.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // danh sách tự dọn qua OnEnable/OnDisable
    public class AirBubble : MonoBehaviour
    {
        [SerializeField] SpriteRenderer view;
        [SerializeField, Min(0.5f)] float regrow = 5f, reach = 2.7f;
        static readonly List<AirBubble> s_all = new List<AirBubble>(16);
        public static IReadOnlyList<AirBubble> All => s_all;
        float _t;
        Vector3 _size;

        public void Configure(SpriteRenderer v) => view = v;
        void Awake() => _size = view.transform.localScale;
        void OnEnable() => s_all.Add(this);
        void OnDisable() => s_all.Remove(this);

        void Update()
        {
            _t = Mathf.Max(0f, _t - Time.deltaTime);
            float k = 1f - Mathf.Clamp01(_t / 1.2f);
            view.enabled = k > 0.02f;
            view.transform.localScale = _size * (k * (1f + 0.07f * Mathf.Sin(Time.time * 2.6f + transform.position.x)));
            view.transform.localPosition = new Vector3(0f, 0.35f * Mathf.Sin(Time.time * 1.5f + transform.position.x), 0f);
            PlayerHealth p = PlayerHealth.Current;
            if (_t > 0f || p == null || BreathMeter.Current == null || BreathMeter.Current.Air > 0.97f) return;
            if (((Vector2)transform.position - p.Center).sqrMagnitude > reach * reach) return;
            BreathMeter.Current.Refill();
            _t = regrow;
            VfxPool.Play(SpriteBankSO.Fx("thuy_splash"), transform.position);
            AudioDirector.Play("water_splash", 0.6f);
        }
    }
}
