using SON.Combat;
using SON.Core;
using SON.Player;
using SON.VFX;
using SON.World;
using UnityEngine;

namespace SON.Chapter
{
    /// <summary>Chum, thùng, sách, bao tải đặt trên đường: chạm thì lắc, đánh hoặc lướt xuyên qua thì vỡ tung. Không cản đường.</summary>
    public class PropBreak : MonoBehaviour, IStrikeReceiver
    {
        [SerializeField] Vector2 size = new Vector2(2f, 2f);
        [Tooltip("0 gốm, 1 gỗ, 2 đá, 3 kim loại.")]
        [SerializeField] int shard;
        [SerializeField] Color spark = new Color(1f, 0.8f, 0.5f);
        float _rock;
        bool _in;

        public Rect StrikeBounds => new Rect((Vector2)transform.position - new Vector2(size.x * 0.5f, 0f), size);
        public void Configure(Vector2 s, int kind, Color c) { size = s; shard = kind; spark = c; }

        void OnEnable() => StrikeReceivers.Add(this);
        void OnDisable() => StrikeReceivers.Remove(this);

        public void Struck(ElementType e, Rect area) => Shatter(area.center.x < transform.position.x ? 1f : -1f);

        void Shatter(float dir)
        {
            Vector2 at = transform.position;
            if (PropFx.Current != null)
            {
                PropFx.Current.Shatter(at, size, shard, 6 + (int)(size.x * 1.6f), new Vector2(dir * 6f, 0f));
                PropFx.Current.Spark(at + Vector2.up * size.y * 0.5f, spark, 8, 5f);
            }
            VfxPool.Play(SpriteBankSO.Fx("shatter_tho"), at + Vector2.up * size.y * 0.5f);
            AudioDirector.PlayAt(shard == 0 ? "prop_pot_break" : "crate_break", at);
            HitstopService.Light();
            gameObject.SetActive(false);
        }

        void Update()
        {
            PlayerHealth p = PlayerHealth.Current;
            if (p == null) return;
            Rect h = p.Hurtbox;
            bool touch = Mathf.Abs(h.center.x - transform.position.x) < size.x * 0.5f + 1f && h.yMin < transform.position.y + size.y && h.yMax > transform.position.y;
            if (touch)
            {
                PlayerMotor m = p.Motor;
                float vx = m != null ? m.Velocity.x : 0f;
                if (m != null && m.IsDashing) { Shatter(Mathf.Sign(vx)); return; }
                if (!_in && Mathf.Abs(vx) > 2f) { _rock = 1f; AudioDirector.PlayAt("prop_rattle", transform.position, 0.5f); }
            }
            _in = touch;
            if (_rock <= 0f) return;
            _rock = Mathf.Max(0f, _rock - Time.deltaTime * 1.8f);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_rock * 21f) * 5f * _rock);
        }
    }
}
