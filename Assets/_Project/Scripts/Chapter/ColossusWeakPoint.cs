using SON.Combat;
using SON.Core;
using SON.World;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>
    /// Một điểm yếu nhỏ trên thân boss: tinh thể xanh gắn vào một khúc (đi theo khúc đó), có máu riêng, đánh vỡ thì tắt.
    /// Vỡ hết thì boss gục; boss đứng dậy thì mọc lại.
    /// </summary>
    [RequireComponent(typeof(CombatTarget))]
    public class ColossusWeakPoint : MonoBehaviour
    {
        [SerializeField] Transform anchor;
        [SerializeField] SpriteRenderer lit, broken, glow;
        [SerializeField] float baseScale = 1f;

        CombatTarget _t;
        float _pop, _seed;
        public CombatTarget Target => _t;
        public bool Alive { get; private set; }

        public void Configure(Transform a, SpriteRenderer on, SpriteRenderer off, SpriteRenderer g) { anchor = a; lit = on; broken = off; glow = g; }

        void Awake()
        {
            _t = GetComponent<CombatTarget>();
            _seed = transform.GetSiblingIndex() * 1.7f;
            _t.DriveKnockback = false;
            _t.TrainingDummy = false;
            _t.RootableFlag = false;
            _t.enabled = false;
            _t.Hit += OnHit;
            Show(false, false);
        }

        void OnDestroy() { if (_t != null) _t.Hit -= OnHit; }

        void Show(bool on, bool off) { lit.enabled = glow.enabled = on; broken.enabled = off; }

        public void Grow(CombatTuningSO tuning, float hp)
        {
            _t.Configure(tuning, ElementType.Kim, 0f, hp);
            _t.enabled = true;
            Alive = true;
            _pop = 1f;
            Show(true, false);
        }

        /// <summary>Tắt không vỡ (boss đang ngủ, đã gục, đã chết).</summary>
        public void Close(bool hidden) { _t.enabled = false; Alive = false; Show(false, !hidden); }

        void OnHit(CombatTarget t, HitReport r)
        {
            _pop = 1f;
            if (PropFx.Current != null) PropFx.Current.Spark(t.Center, new Color(0.5f, 0.95f, 1f), 7, 7f, 0.5f);
            AudioDirector.PlayAt("boss_weak_hit", t.Center);
        }

        /// <summary>Boss gọi mỗi khung, sau khi đã đặt xong các khúc. Trả về true đúng khung bị vỡ.</summary>
        public bool Tick(float dt)
        {
            Vector3 p = anchor.position;
            transform.position = new Vector3(p.x, p.y - _t.Size.y * 0.5f, 0f);
            _pop = Mathf.MoveTowards(_pop, 0f, dt * 4f);
            float s = baseScale * (1f + 0.45f * _pop + 0.07f * Mathf.Sin(Time.time * 5f + _seed));
            Transform v = lit.transform;
            v.localScale = new Vector3(s, s, 1f);
            v.localRotation = Quaternion.Euler(0f, 0f, 8f * Mathf.Sin(Time.time * 1.7f + _seed));
            if (!Alive || _t.IsAlive) return false;
            Close(false);
            if (PropFx.Current != null) { PropFx.Current.Shatter(p, new Vector2(2f, 2f), 3, 9, Vector2.up * 3f); PropFx.Current.Spark(p, new Color(0.6f, 0.97f, 1f), 26, 12f, 0.8f); }
            VfxPoolPlay(p);
            return true;
        }

        static void VfxPoolPlay(Vector3 p)
        {
            SON.VFX.VfxClipSO c = SpriteBankSO.Fx("shatter_kim");
            if (c != null) SON.VFX.VfxPool.Play(c, p);
        }
    }
}
