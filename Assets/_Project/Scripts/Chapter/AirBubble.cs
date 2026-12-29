using System.Collections.Generic;
using SON.Combat;
using SON.VFX;
using UnityEngine;

namespace SON.Chapter
{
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
