using System.Collections.Generic;
using UnityEngine;

namespace SON.World
{
    /// <summary>
    /// Hồi Sinh Màu Sắc (spec §8.5): hiện dần một bộ nền thế giới (vd. bản "đã khôi phục" của một vùng, hay giai đoạn kế
    /// của Thung Lũng Lõi) đè lên bộ cũ. Mọi <see cref="SpriteRenderer"/> của bộ mới đi từ trong suốt tới rõ hẳn trong
    /// <see cref="Duration"/> giây; xong thì huỷ bộ cũ. Trong lúc hiện dần, bộ mới được nâng thứ tự vẽ (sortingOrder) để luôn vẽ
    /// sau bộ cũ (hai bộ có cùng độ sâu từng tầng); xong thì trả lại.
    /// </summary>
    public class WorldArtFade : MonoBehaviour
    {
        [Tooltip("Số giây hiện dần.")]
        [SerializeField, Min(0f)] float duration = 2f;
        [Tooltip("Nâng thứ tự vẽ của bộ mới trong lúc hiện dần.")]
        [SerializeField] int orderBoost = 1;

        readonly List<SpriteRenderer> _sprites = new();
        readonly List<float> _alpha = new();
        GameObject _old;
        float _t;

        public float Duration { get => duration; set => duration = Mathf.Max(0f, value); }
        public bool Running => _t < 1f;

        /// <summary>Bắt đầu hiện dần đối tượng này (bộ mới) đè lên <paramref name="old"/>; <paramref name="old"/> bị huỷ khi xong.</summary>
        public void Begin(GameObject old)
        {
            _old = old;
            _sprites.Clear();
            _alpha.Clear();
            GetComponentsInChildren(true, _sprites);
            foreach (var s in _sprites) _alpha.Add(s.color.a);
            foreach (var s in _sprites) s.sortingOrder += orderBoost;
            _t = duration > 0f ? 0f : 1f;
            Apply();
            if (_t >= 1f) Finish();
        }

        void Update()
        {
            if (_t >= 1f) return;
            _t = Mathf.MoveTowards(_t, 1f, Time.unscaledDeltaTime / Mathf.Max(0.0001f, duration));
            Apply();
            if (_t >= 1f) Finish();
        }

        void Apply()
        {
            float k = Mathf.SmoothStep(0f, 1f, _t);
            for (int i = 0; i < _sprites.Count; i++)
            {
                if (_sprites[i] == null) continue;
                var c = _sprites[i].color;
                c.a = _alpha[i] * k;
                _sprites[i].color = c;
            }
        }

        void Finish()
        {
            if (_old != null) Destroy(_old);
            _old = null;
            foreach (var s in _sprites) if (s != null) s.sortingOrder -= orderBoost;
            enabled = false;
        }
    }
}
